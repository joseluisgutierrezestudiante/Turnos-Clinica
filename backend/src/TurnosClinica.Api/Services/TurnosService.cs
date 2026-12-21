using Microsoft.EntityFrameworkCore;
using TurnosClinica.Api.Dtos.Common;
using TurnosClinica.Api.Dtos.Turnos;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Domain.Interfaces;
using TurnosClinica.Domain.Services;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Api.Services;

public sealed record ActorSesion(int UsuarioId, Rol Rol, int? DoctorId, int? PacienteId);

public sealed class TurnosService
{
    private const int MaxIntentosCodigo = 3;

    private readonly ClinicaDbContext _db;
    private readonly ITurnoRepository _turnos;

    public TurnosService(ClinicaDbContext db, ITurnoRepository turnos)
    {
        _db = db;
        _turnos = turnos;
    }

    public async Task<PagedResult<TurnoDto>> ListarAsync(
        FiltroTurnos filtro,
        int pagina,
        int tamano,
        ActorSesion actor,
        CancellationToken ct)
    {
        if (actor.Rol == Rol.PACIENTE)
        {
            filtro = filtro with
            {
                PacienteId = actor.PacienteId
                    ?? throw new NoAutorizadoException("El usuario no tiene ficha de paciente.")
            };
        }
        else if (actor.Rol == Rol.DOCTOR)
        {
            filtro = filtro with
            {
                DoctorId = actor.DoctorId
                    ?? throw new NoAutorizadoException("El usuario no tiene ficha de doctor.")
            };
        }

        var (p, t, _) = Paginacion.Normalizar(pagina, tamano);
        var resultado = await _turnos.GetPorRangoAsync(filtro, p, t, ct);

        return new PagedResult<TurnoDto>(
            resultado.Items.Select(Mapear).ToList(),
            resultado.Total,
            p,
            t);
    }

    public async Task<IReadOnlyList<SlotDto>> DisponiblesAsync(
        int doctorId,
        int servicioId,
        DateTime fecha,
        CancellationToken ct)
    {
        if (!await _db.Doctores.AnyAsync(d => d.Id == doctorId && d.Activo, ct))
        {
            throw new NoEncontradoException("Doctor", doctorId);
        }

        var servicio = await _db.Servicios
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == servicioId && s.Activo, ct)
            ?? throw new NoEncontradoException("Servicio", servicioId);

        var desde = fecha.Date;
        var hasta = desde.AddDays(1);

        var horarios = await _db.Horarios
            .AsNoTracking()
            .Where(h => h.DoctorId == doctorId)
            .ToListAsync(ct);

        var ausencias = await _db.Ausencias
            .AsNoTracking()
            .Where(a => a.DoctorId == doctorId
                        && a.Estado == EstadoAusencia.APROBADA
                        && a.Desde < hasta
                        && a.Hasta > desde)
            .ToListAsync(ct);

        var ocupados = await _turnos.GetActivosEnRangoAsync(doctorId, desde, hasta, ct);

        var slots = DisponibilidadRules.CalcularSlots(
            desde, horarios, ausencias, ocupados, servicio.DuracionMin, DateTime.Now);

        return slots
            .Select(s => new SlotDto(
                desde + s,
                desde + s + TimeSpan.FromMinutes(servicio.DuracionMin)))
            .ToList();
    }

    public async Task<TurnoDto> AgendarAsync(TurnoRequest peticion, ActorSesion actor, CancellationToken ct)
    {
        var pacienteId = ResolverPaciente(peticion.PacienteId, actor);

        if (!await _db.Pacientes.AnyAsync(p => p.Id == pacienteId && p.Activo, ct))
        {
            throw new NoEncontradoException("Paciente", pacienteId);
        }

        if (!await _db.Doctores.AnyAsync(d => d.Id == peticion.DoctorId && d.Activo, ct))
        {
            throw new NoEncontradoException("Doctor", peticion.DoctorId);
        }

        var servicio = await _db.Servicios
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == peticion.ServicioId && s.Activo, ct)
            ?? throw new NoEncontradoException("Servicio", peticion.ServicioId);

        if (peticion.ConsultorioId is not null &&
            !await _db.Consultorios.AnyAsync(c => c.Id == peticion.ConsultorioId && c.Activo, ct))
        {
            throw new NoEncontradoException("Consultorio", peticion.ConsultorioId);
        }

        if (peticion.FechaInicio == default)
        {
            throw new ValidacionException("Debe indicar la fecha del turno.", "FECHA_REQUERIDA");
        }

        var inicio = peticion.FechaInicio;
        var fin = inicio.AddMinutes(servicio.DuracionMin);

        await ValidarAgendaAsync(peticion.DoctorId, inicio, fin, ct);

        var turnoId = 0;

        for (var intento = 1; ; intento++)
        {
            await using var transaccion = await _db.Database.BeginTransactionAsync(ct);

            try
            {
                await _turnos.BloquearDoctorAsync(peticion.DoctorId, ct);

                if (peticion.ConsultorioId is not null)
                {
                    await _turnos.BloquearConsultorioAsync(peticion.ConsultorioId.Value, ct);
                }

                if (await _turnos.ExisteSolapeDoctorAsync(peticion.DoctorId, null, inicio, fin, ct))
                {
                    throw new ConflictoException(
                        "El doctor ya tiene un turno en ese horario.", "TURNO_SOLAPADO");
                }

                if (peticion.ConsultorioId is not null &&
                    await _turnos.ExisteSolapeConsultorioAsync(peticion.ConsultorioId.Value, null, inicio, fin, ct))
                {
                    throw new ConflictoException(
                        "El consultorio ya está ocupado en ese horario.", "CONSULTORIO_OCUPADO");
                }

                var turno = new Turno
                {
                    Codigo = await _turnos.GenerarCodigoAsync(inicio, ct),
                    PacienteId = pacienteId,
                    DoctorId = peticion.DoctorId,
                    ServicioId = peticion.ServicioId,
                    ConsultorioId = peticion.ConsultorioId,
                    FechaInicio = inicio,
                    FechaFin = fin,
                    MotivoConsulta = peticion.MotivoConsulta?.Trim(),
                    Notas = peticion.Notas?.Trim(),
                    CreadoPorId = actor.UsuarioId
                };

                await _turnos.AgregarAsync(turno, ct);
                await _db.SaveChangesAsync(ct);
                await transaccion.CommitAsync(ct);

                turnoId = turno.Id;
                break;
            }
            catch (DbUpdateException) when (intento < MaxIntentosCodigo)
            {
                await transaccion.RollbackAsync(ct);
                _db.ChangeTracker.Clear();
            }
        }

        return await ObtenerDtoAsync(turnoId, ct);
    }

    public async Task<TurnoDto> ReprogramarAsync(
        int id,
        ReprogramarRequest peticion,
        ActorSesion actor,
        CancellationToken ct)
    {
        var turno = await ObtenerParaAccionAsync(id, ct);
        ExigirStaffODoctor(turno, actor);

        if (peticion.FechaInicio == default)
        {
            throw new ValidacionException("Debe indicar la fecha del turno.", "FECHA_REQUERIDA");
        }

        var doctorId = peticion.DoctorId ?? turno.DoctorId;
        var consultorioId = peticion.ConsultorioId ?? turno.ConsultorioId;
        var duracion = turno.FechaFin - turno.FechaInicio;
        var inicio = peticion.FechaInicio;
        var fin = inicio + duracion;

        if (!await _db.Doctores.AnyAsync(d => d.Id == doctorId && d.Activo, ct))
        {
            throw new NoEncontradoException("Doctor", doctorId);
        }

        if (consultorioId is not null &&
            !await _db.Consultorios.AnyAsync(c => c.Id == consultorioId && c.Activo, ct))
        {
            throw new NoEncontradoException("Consultorio", consultorioId);
        }

        await ValidarAgendaAsync(doctorId, inicio, fin, ct);

        await using var transaccion = await _db.Database.BeginTransactionAsync(ct);

        await _turnos.BloquearDoctorAsync(doctorId, ct);

        if (consultorioId is not null)
        {
            await _turnos.BloquearConsultorioAsync(consultorioId.Value, ct);
        }

        if (await _turnos.ExisteSolapeDoctorAsync(doctorId, turno.Id, inicio, fin, ct))
        {
            throw new ConflictoException("El doctor ya tiene un turno en ese horario.", "TURNO_SOLAPADO");
        }

        if (consultorioId is not null &&
            await _turnos.ExisteSolapeConsultorioAsync(consultorioId.Value, turno.Id, inicio, fin, ct))
        {
            throw new ConflictoException("El consultorio ya está ocupado en ese horario.", "CONSULTORIO_OCUPADO");
        }

        turno.DoctorId = doctorId;
        turno.ConsultorioId = consultorioId;
        turno.Reprogramar(inicio, fin);

        await _db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);

        return Mapear(turno);
    }

    public async Task<TurnoDto> ConfirmarAsync(int id, ActorSesion actor, CancellationToken ct)
    {
        var turno = await ObtenerParaAccionAsync(id, ct);
        ExigirStaffODoctor(turno, actor);

        turno.CambiarEstado(EstadoTurno.CONFIRMADA);
        await _db.SaveChangesAsync(ct);

        return Mapear(turno);
    }

    public async Task<TurnoDto> CancelarAsync(
        int id,
        CancelarRequest peticion,
        ActorSesion actor,
        CancellationToken ct)
    {
        var turno = await ObtenerParaAccionAsync(id, ct);

        var esStaff = actor.Rol is Rol.ADMIN or Rol.RECEPCION;
        var esDoctorPropio = actor.Rol == Rol.DOCTOR && actor.DoctorId == turno.DoctorId;
        var esPacientePropio = actor.Rol == Rol.PACIENTE && actor.PacienteId == turno.PacienteId;

        if (!esStaff && !esDoctorPropio && !esPacientePropio)
        {
            throw new NoAutorizadoException("No puede cancelar ese turno.");
        }

        turno.CambiarEstado(EstadoTurno.CANCELADA, peticion.Motivo, actor.UsuarioId);
        await _db.SaveChangesAsync(ct);

        return Mapear(turno);
    }

    public async Task<TurnoDto> AtenderAsync(int id, ActorSesion actor, CancellationToken ct)
    {
        var turno = await ObtenerParaAccionAsync(id, ct);
        ExigirStaffODoctor(turno, actor);

        var destino = turno.Estado switch
        {
            EstadoTurno.CONFIRMADA => EstadoTurno.EN_ATENCION,
            EstadoTurno.EN_ATENCION => EstadoTurno.ATENDIDA,
            _ => throw new ConflictoException(
                "El turno no está en un estado atendible.", "TURNO_NO_ATENDIBLE")
        };

        turno.CambiarEstado(destino);
        await _db.SaveChangesAsync(ct);

        return Mapear(turno);
    }

    public async Task<TurnoDto> NoAsistioAsync(int id, ActorSesion actor, CancellationToken ct)
    {
        var turno = await ObtenerParaAccionAsync(id, ct);
        ExigirStaffODoctor(turno, actor);

        turno.CambiarEstado(EstadoTurno.NO_ASISTIO);
        await _db.SaveChangesAsync(ct);

        return Mapear(turno);
    }

    private int ResolverPaciente(int? pacienteIdPeticion, ActorSesion actor)
    {
        if (actor.Rol == Rol.PACIENTE)
        {
            var propio = actor.PacienteId
                ?? throw new NoAutorizadoException("El usuario no tiene ficha de paciente.");

            if (pacienteIdPeticion is not null && pacienteIdPeticion != propio)
            {
                throw new NoAutorizadoException("Solo puede agendar turnos para sí mismo.");
            }

            return propio;
        }

        if (actor.Rol is not (Rol.ADMIN or Rol.RECEPCION))
        {
            throw new NoAutorizadoException("Su rol no permite agendar turnos.");
        }

        return pacienteIdPeticion
            ?? throw new ValidacionException("Debe indicar el paciente.", "PACIENTE_REQUERIDO");
    }

    private async Task ValidarAgendaAsync(int doctorId, DateTime inicio, DateTime fin, CancellationToken ct)
    {
        if (!AgendaRules.EsFuturo(inicio, DateTime.Now, TimeSpan.Zero))
        {
            throw new ValidacionException("El turno debe ser en el futuro.", "FECHA_PASADA");
        }

        var dia = AgendaRules.DiaDeSemana(inicio);

        var horarios = await _db.Horarios
            .AsNoTracking()
            .Where(h => h.DoctorId == doctorId && h.Activo)
            .ToListAsync(ct);

        var provisorio = new Turno { FechaInicio = inicio, FechaFin = fin };

        if (!AgendaRules.ContenidoEnJornada(provisorio, horarios.Where(h => (int)h.DiaSemana == dia)))
        {
            throw new ConflictoException(
                "El horario solicitado está fuera de la jornada del doctor.", "FUERA_DE_JORNADA");
        }

        if (await _db.Ausencias.AnyAsync(
                a => a.DoctorId == doctorId
                     && a.Estado == EstadoAusencia.APROBADA
                     && a.Desde < fin
                     && a.Hasta > inicio,
                ct))
        {
            throw new ConflictoException("El doctor no está disponible en ese horario.", "DOCTOR_AUSENTE");
        }
    }

    private async Task<Turno> ObtenerParaAccionAsync(int id, CancellationToken ct) =>
        await _turnos.GetParaCambioAsync(id, ct) ?? throw new NoEncontradoException("Turno", id);

    private static void ExigirStaffODoctor(Turno turno, ActorSesion actor)
    {
        var permitido = actor.Rol is Rol.ADMIN or Rol.RECEPCION
                        || (actor.Rol == Rol.DOCTOR && actor.DoctorId == turno.DoctorId);

        if (!permitido)
        {
            throw new NoAutorizadoException("No tiene permiso sobre ese turno.");
        }
    }

    private async Task<TurnoDto> ObtenerDtoAsync(int id, CancellationToken ct) =>
        Mapear(await _turnos.GetDetalladoAsync(id, ct) ?? throw new NoEncontradoException("Turno", id));

    private static TurnoDto Mapear(Turno t) => new(
        t.Id,
        t.Codigo,
        t.PacienteId,
        NombreCompleto(t.Paciente.Nombre, t.Paciente.Apellidos),
        t.DoctorId,
        t.Doctor.User.Nombre,
        t.ServicioId,
        t.Servicio.Nombre,
        t.ConsultorioId,
        t.Consultorio?.Nombre,
        t.FechaInicio,
        t.FechaFin,
        t.Estado,
        t.MotivoConsulta,
        t.Notas,
        t.MotivoCancelacion,
        t.ConfirmadaEn,
        t.FinalizadaEn,
        t.CreatedAt);

    private static string NombreCompleto(string nombre, string? apellidos) =>
        string.IsNullOrWhiteSpace(apellidos) ? nombre : $"{nombre} {apellidos}";
}
