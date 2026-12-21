using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Api.Dtos.Turnos;

public sealed record SlotDto(DateTime Inicio, DateTime Fin);

public sealed record TurnoDto(
    int Id,
    string Codigo,
    int PacienteId,
    string Paciente,
    int DoctorId,
    string Doctor,
    int ServicioId,
    string Servicio,
    int? ConsultorioId,
    string? Consultorio,
    DateTime FechaInicio,
    DateTime FechaFin,
    EstadoTurno Estado,
    string? MotivoConsulta,
    string? Notas,
    string? MotivoCancelacion,
    DateTime? ConfirmadaEn,
    DateTime? FinalizadaEn,
    DateTime CreatedAt);

public sealed record TurnoRequest(
    int? PacienteId,
    int DoctorId,
    int ServicioId,
    int? ConsultorioId,
    DateTime FechaInicio,
    string? MotivoConsulta,
    string? Notas);

public sealed record ReprogramarRequest(
    DateTime FechaInicio,
    int? DoctorId,
    int? ConsultorioId);

public sealed record CancelarRequest(string? Motivo);
