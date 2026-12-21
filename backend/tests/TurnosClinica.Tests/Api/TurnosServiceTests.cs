using Microsoft.EntityFrameworkCore;
using TurnosClinica.Api.Dtos.Turnos;
using TurnosClinica.Api.Services;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;
using TurnosClinica.Domain.Services;
using TurnosClinica.Infrastructure.Data;
using TurnosClinica.Infrastructure.Repositories;
using TurnosClinica.Tests.Infrastructure;

namespace TurnosClinica.Tests.Api;

public class TurnosServiceTests
{
    private static readonly ActorSesion Recepcion = new(1, Rol.RECEPCION, null, null);
    private static readonly DateTime Fecha = DateTime.Today.AddDays(1).Date;

    [Fact]
    public async Task Agendar_TurnoValido_CreaTurnoPendienteConCodigo()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        var dto = await turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), "Control", null),
            Recepcion,
            CancellationToken.None);

        Assert.Equal(EstadoTurno.PENDIENTE, dto.Estado);
        Assert.Equal($"T-{Fecha.Year}-00001", dto.Codigo);
        Assert.Equal("Ana Pérez", dto.Paciente);
        Assert.Equal("Consulta", dto.Servicio);
        Assert.Equal(1, await bd.Db.Turnos.CountAsync());
    }

    [Fact]
    public async Task Agendar_SolapeConOtroTurno_LanzaConflicto()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        await turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), null, null),
            Recepcion,
            CancellationToken.None);

        var ex = await Assert.ThrowsAsync<ConflictoException>(() => turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9).AddMinutes(15), null, null),
            Recepcion,
            CancellationToken.None));

        Assert.Equal("TURNO_SOLAPADO", ex.Codigo);
        Assert.Equal(1, await bd.Db.Turnos.CountAsync());
    }

    [Fact]
    public async Task Agendar_MismaHoraMismoDoctor_DosSolicitudes_DevuelveConflictoYUnSoloTurno()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        await turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), null, null),
            Recepcion,
            CancellationToken.None);

        var ex = await Assert.ThrowsAsync<ConflictoException>(() => turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), null, null),
            Recepcion,
            CancellationToken.None));

        Assert.Equal("TURNO_SOLAPADO", ex.Codigo);
        Assert.Equal(1, await bd.Db.Turnos.CountAsync(t => t.DoctorId == doctorId && t.FechaInicio == Fecha.AddHours(9)));
    }

    [Fact]
    public async Task Agendar_DuranteAusenciaAprobada_LanzaConflicto()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        bd.Db.Ausencias.Add(new Ausencia
        {
            DoctorId = doctorId,
            Desde = Fecha.AddHours(9),
            Hasta = Fecha.AddHours(12),
            Tipo = TipoAusencia.VACACIONES,
            Motivo = "Vacaciones",
            Estado = EstadoAusencia.APROBADA
        });
        await bd.Db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<ConflictoException>(() => turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(10), null, null),
            Recepcion,
            CancellationToken.None));

        Assert.Equal("DOCTOR_AUSENTE", ex.Codigo);
        Assert.Equal(0, await bd.Db.Turnos.CountAsync());
    }

    [Fact]
    public async Task Agendar_FueraDeJornada_LanzaConflicto()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        var ex = await Assert.ThrowsAsync<ConflictoException>(() => turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(13), null, null),
            Recepcion,
            CancellationToken.None));

        Assert.Equal("FUERA_DE_JORNADA", ex.Codigo);
    }

    [Fact]
    public async Task Cancelar_Turno_LiberaElSlot()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        var creado = await turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), null, null),
            Recepcion,
            CancellationToken.None);

        var cancelado = await turnos.CancelarAsync(
            creado.Id, new CancelarRequest("El paciente no puede asistir"), Recepcion, CancellationToken.None);

        Assert.Equal(EstadoTurno.CANCELADA, cancelado.Estado);

        var nuevo = await turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), null, null),
            Recepcion,
            CancellationToken.None);

        Assert.Equal(EstadoTurno.PENDIENTE, nuevo.Estado);
    }

    [Fact]
    public async Task Atender_ConfirmadoYEnAtencion_AvanzaLaMaquinaDeEstados()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        var creado = await turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), null, null),
            Recepcion,
            CancellationToken.None);

        var confirmado = await turnos.ConfirmarAsync(creado.Id, Recepcion, CancellationToken.None);
        Assert.Equal(EstadoTurno.CONFIRMADA, confirmado.Estado);

        var enAtencion = await turnos.AtenderAsync(creado.Id, Recepcion, CancellationToken.None);
        Assert.Equal(EstadoTurno.EN_ATENCION, enAtencion.Estado);

        var atendido = await turnos.AtenderAsync(creado.Id, Recepcion, CancellationToken.None);
        Assert.Equal(EstadoTurno.ATENDIDA, atendido.Estado);
    }

    [Fact]
    public async Task NoAsistio_DesdePendiente_LanzaTransicionInvalida()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        var creado = await turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), null, null),
            Recepcion,
            CancellationToken.None);

        var ex = await Assert.ThrowsAsync<ConflictoException>(
            () => turnos.NoAsistioAsync(creado.Id, Recepcion, CancellationToken.None));

        Assert.Equal("TRANSICION_INVALIDA", ex.Codigo);
    }

    [Fact]
    public async Task Cancelar_PacienteAjeno_LanzaNoAutorizado()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        var creado = await turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), null, null),
            Recepcion,
            CancellationToken.None);

        var otroPaciente = new ActorSesion(2, Rol.PACIENTE, null, pacienteId + 1);

        await Assert.ThrowsAsync<NoAutorizadoException>(() => turnos.CancelarAsync(
            creado.Id, new CancelarRequest("motivo"), otroPaciente, CancellationToken.None));
    }

    [Fact]
    public async Task Reprogramar_TurnoConfirmado_CambiaFechaYVuelveAPendiente()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        var creado = await turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), null, null),
            Recepcion,
            CancellationToken.None);

        await turnos.ConfirmarAsync(creado.Id, Recepcion, CancellationToken.None);

        var nuevaFecha = Fecha.AddHours(10);
        var reprogramado = await turnos.ReprogramarAsync(
            creado.Id,
            new ReprogramarRequest(nuevaFecha, null, null),
            Recepcion,
            CancellationToken.None);

        Assert.Equal(nuevaFecha, reprogramado.FechaInicio);
        Assert.Equal(EstadoTurno.PENDIENTE, reprogramado.Estado);
        Assert.Null(reprogramado.ConfirmadaEn);
    }

    [Fact]
    public async Task Disponibles_ConTurnoOcupado_ExcluyeEseSlot()
    {
        using var bd = new SqliteDb();
        var (turnos, _, doctorId, servicioId, pacienteId) = await SembrarAsync(bd.Db);

        var antes = await turnos.DisponiblesAsync(doctorId, servicioId, Fecha, CancellationToken.None);
        Assert.Contains(antes, s => s.Inicio == Fecha.AddHours(9));

        await turnos.AgendarAsync(
            new TurnoRequest(pacienteId, doctorId, servicioId, null, Fecha.AddHours(9), null, null),
            Recepcion,
            CancellationToken.None);

        var despues = await turnos.DisponiblesAsync(doctorId, servicioId, Fecha, CancellationToken.None);
        Assert.DoesNotContain(despues, s => s.Inicio == Fecha.AddHours(9));
        Assert.Equal(antes.Count - 1, despues.Count);
    }

    [Fact]
    public async Task Disponibles_DuranteAusenciaAprobada_NoMuestraSlots()
    {
        using var bd = new SqliteDb();
        var (turnos, db, doctorId, servicioId, _) = await SembrarAsync(bd.Db);

        db.Ausencias.Add(new Ausencia
        {
            DoctorId = doctorId,
            Desde = Fecha.AddHours(9),
            Hasta = Fecha.AddHours(12),
            Tipo = TipoAusencia.VACACIONES,
            Estado = EstadoAusencia.APROBADA
        });
        await db.SaveChangesAsync();

        var slots = await turnos.DisponiblesAsync(doctorId, servicioId, Fecha, CancellationToken.None);

        Assert.Empty(slots);
    }

    private static async Task<(TurnosService Servicio, ClinicaDbContext Db, int DoctorId, int ServicioId, int PacienteId)>
        SembrarAsync(ClinicaDbContext db)
    {
        var doctor = new Doctor
        {
            User = new User
            {
                Nombre = "Dra. Laura Méndez",
                Email = "laura@test.com",
                PasswordHash = "hash",
                Rol = Rol.DOCTOR
            },
            Activo = true
        };

        var paciente = new Paciente
        {
            Nombre = "Ana",
            Apellidos = "Pérez",
            NumeroHistoria = "HC-000001"
        };

        var servicio = new Servicio
        {
            Nombre = "Consulta",
            DuracionMin = 30,
            Precio = 1000m,
            Activo = true
        };

        db.Doctores.Add(doctor);
        db.Pacientes.Add(paciente);
        db.Servicios.Add(servicio);

        db.Horarios.Add(new Horario
        {
            Doctor = doctor,
            DiaSemana = (DiaSemana)AgendaRules.DiaDeSemana(Fecha),
            HoraInicio = TimeSpan.FromHours(9),
            HoraFin = TimeSpan.FromHours(12),
            IntervaloMin = 30,
            Activo = true
        });

        await db.SaveChangesAsync();

        return (new TurnosService(db, new TurnoRepository(db)), db, doctor.Id, servicio.Id, paciente.Id);
    }
}
