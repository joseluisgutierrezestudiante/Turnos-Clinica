using Microsoft.EntityFrameworkCore;
using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Interfaces;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Infrastructure.Repositories;

public class TurnoRepository : ITurnoRepository
{
    private const int DigitosCodigo = 5;

    private readonly ClinicaDbContext _db;

    public TurnoRepository(ClinicaDbContext db)
    {
        _db = db;
    }

    private bool EsMySql =>
        _db.Database.ProviderName?.Contains("MySql", StringComparison.OrdinalIgnoreCase) == true;

    public async Task<PaginaTurnos> GetPorRangoAsync(
        FiltroTurnos f,
        int pagina,
        int tamano,
        CancellationToken ct = default)
    {
        var query = _db.Turnos
            .AsNoTracking()
            .Include(t => t.Paciente)
            .Include(t => t.Doctor).ThenInclude(d => d.User)
            .Include(t => t.Doctor).ThenInclude(d => d.Especialidad)
            .Include(t => t.Servicio)
            .Include(t => t.Consultorio)
            .Where(t => t.FechaInicio < f.Hasta && t.FechaFin > f.Desde);

        if (f.DoctorId is not null)
        {
            query = query.Where(t => t.DoctorId == f.DoctorId);
        }

        if (f.PacienteId is not null)
        {
            query = query.Where(t => t.PacienteId == f.PacienteId);
        }

        if (f.Estado is not null)
        {
            query = query.Where(t => t.Estado == f.Estado);
        }

        if (!string.IsNullOrWhiteSpace(f.Busqueda))
        {
            var busqueda = f.Busqueda.Trim();
            query = query.Where(t =>
                t.Codigo.Contains(busqueda) ||
                t.Paciente.Nombre.Contains(busqueda) ||
                (t.Paciente.Apellidos != null && t.Paciente.Apellidos.Contains(busqueda)) ||
                t.Doctor.User.Nombre.Contains(busqueda));
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(t => t.FechaInicio)
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToListAsync(ct);

        return new PaginaTurnos(items, total);
    }

    public Task<Turno?> GetDetalladoAsync(int id, CancellationToken ct = default) =>
        _db.Turnos
            .AsNoTracking()
            .Include(t => t.Paciente)
            .Include(t => t.Doctor).ThenInclude(d => d.User)
            .Include(t => t.Doctor).ThenInclude(d => d.Especialidad)
            .Include(t => t.Servicio)
            .Include(t => t.Consultorio)
            .Include(t => t.CreadoPor)
            .Include(t => t.CanceladoPor)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<Turno?> GetParaCambioAsync(int id, CancellationToken ct = default) =>
        _db.Turnos
            .Include(t => t.Paciente)
            .Include(t => t.Doctor).ThenInclude(d => d.User)
            .Include(t => t.Servicio)
            .Include(t => t.Consultorio)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task<List<Turno>> GetActivosEnRangoAsync(
        int doctorId,
        DateTime desde,
        DateTime hasta,
        CancellationToken ct = default) =>
        _db.Turnos
            .AsNoTracking()
            .Where(t => t.DoctorId == doctorId
                        && t.Estado != EstadoTurno.CANCELADA
                        && t.FechaInicio < hasta
                        && t.FechaFin > desde)
            .ToListAsync(ct);

    public Task<bool> ExisteSolapeDoctorAsync(
        int doctorId,
        int? turnoExcluido,
        DateTime inicio,
        DateTime fin,
        CancellationToken ct = default) =>
        _db.Turnos.AnyAsync(
            t => t.DoctorId == doctorId
                 && t.Estado != EstadoTurno.CANCELADA
                 && (turnoExcluido == null || t.Id != turnoExcluido)
                 && t.FechaInicio < fin
                 && t.FechaFin > inicio,
            ct);

    public Task<bool> ExisteSolapeConsultorioAsync(
        int consultorioId,
        int? turnoExcluido,
        DateTime inicio,
        DateTime fin,
        CancellationToken ct = default) =>
        _db.Turnos.AnyAsync(
            t => t.ConsultorioId == consultorioId
                 && t.Estado != EstadoTurno.CANCELADA
                 && (turnoExcluido == null || t.Id != turnoExcluido)
                 && t.FechaInicio < fin
                 && t.FechaFin > inicio,
            ct);

    public async Task BloquearDoctorAsync(int doctorId, CancellationToken ct = default)
    {
        if (!EsMySql)
        {
            return;
        }

        await _db.Database
            .ExecuteSqlInterpolatedAsync($"SELECT Id FROM doctores WHERE Id = {doctorId} FOR UPDATE", ct);
    }

    public async Task BloquearConsultorioAsync(int consultorioId, CancellationToken ct = default)
    {
        if (!EsMySql)
        {
            return;
        }

        await _db.Database
            .ExecuteSqlInterpolatedAsync($"SELECT Id FROM consultorios WHERE Id = {consultorioId} FOR UPDATE", ct);
    }

    public async Task<string> GenerarCodigoAsync(DateTime fecha, CancellationToken ct = default)
    {
        var prefijo = $"T-{fecha.Year}-";

        var ultimo = await _db.Turnos
            .Where(t => t.Codigo.StartsWith(prefijo))
            .OrderByDescending(t => t.Codigo)
            .Select(t => t.Codigo)
            .FirstOrDefaultAsync(ct);

        var siguiente = 1;

        if (!string.IsNullOrEmpty(ultimo))
        {
            var parte = ultimo.AsSpan(prefijo.Length);
            if (int.TryParse(parte, out var numero) && numero >= siguiente)
            {
                siguiente = numero + 1;
            }
        }

        return $"{prefijo}{siguiente.ToString().PadLeft(DigitosCodigo, '0')}";
    }

    public Task AgregarAsync(Turno turno, CancellationToken ct = default)
    {
        _db.Turnos.Add(turno);
        return Task.CompletedTask;
    }
}
