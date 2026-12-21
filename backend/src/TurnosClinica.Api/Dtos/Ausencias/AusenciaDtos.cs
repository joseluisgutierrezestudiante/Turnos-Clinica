using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Api.Dtos.Ausencias;

public sealed record AusenciaDto(
    int Id,
    int DoctorId,
    string Doctor,
    DateTime Desde,
    DateTime Hasta,
    TipoAusencia Tipo,
    string? Motivo,
    EstadoAusencia Estado,
    int? AprobadaPorId,
    string? AprobadaPor,
    DateTime CreatedAt);

public sealed record AusenciaRequest(
    int? DoctorId,
    DateTime Desde,
    DateTime Hasta,
    TipoAusencia Tipo,
    string? Motivo);
