using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Domain.Interfaces;

public sealed record FiltroTurnos(
    DateTime Desde,
    DateTime Hasta,
    int? DoctorId = null,
    int? PacienteId = null,
    EstadoTurno? Estado = null,
    string? Busqueda = null);

public sealed record PaginaTurnos(IReadOnlyList<Turno> Items, int Total);

public interface ITurnoRepository
{
    Task<PaginaTurnos> GetPorRangoAsync(
        FiltroTurnos filtro,
        int pagina,
        int tamano,
        CancellationToken ct = default);

    Task<Turno?> GetDetalladoAsync(int id, CancellationToken ct = default);

    Task<Turno?> GetParaCambioAsync(int id, CancellationToken ct = default);

    Task<List<Turno>> GetActivosEnRangoAsync(
        int doctorId,
        DateTime desde,
        DateTime hasta,
        CancellationToken ct = default);

    Task<bool> ExisteSolapeDoctorAsync(
        int doctorId,
        int? turnoExcluido,
        DateTime inicio,
        DateTime fin,
        CancellationToken ct = default);

    Task<bool> ExisteSolapeConsultorioAsync(
        int consultorioId,
        int? turnoExcluido,
        DateTime inicio,
        DateTime fin,
        CancellationToken ct = default);

    Task BloquearDoctorAsync(int doctorId, CancellationToken ct = default);

    Task BloquearConsultorioAsync(int consultorioId, CancellationToken ct = default);

    Task<string> GenerarCodigoAsync(DateTime fecha, CancellationToken ct = default);

    Task AgregarAsync(Turno turno, CancellationToken ct = default);
}
