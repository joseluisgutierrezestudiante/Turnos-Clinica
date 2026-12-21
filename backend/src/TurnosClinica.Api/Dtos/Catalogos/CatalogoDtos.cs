using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Api.Dtos.Catalogos;

public sealed record EspecialidadDto(int Id, string Nombre, string? Descripcion, bool Activo);

public sealed record EspecialidadRequest(string Nombre, string? Descripcion, bool Activo = true);

public sealed record ConsultorioDto(int Id, string Nombre, string? Piso, bool Activo);

public sealed record ConsultorioRequest(string Nombre, string? Piso, bool Activo = true);

public sealed record ServicioDto(
    int Id,
    string Nombre,
    string? Descripcion,
    int? EspecialidadId,
    string? Especialidad,
    int DuracionMin,
    decimal Precio,
    bool Activo);

public sealed record ServicioRequest(
    string Nombre,
    string? Descripcion,
    int? EspecialidadId,
    int DuracionMin,
    decimal Precio,
    bool Activo = true);

public sealed record HorarioDto(
    int Id,
    int DoctorId,
    string Doctor,
    DiaSemana DiaSemana,
    TimeSpan HoraInicio,
    TimeSpan HoraFin,
    int IntervaloMin,
    bool Activo);

public sealed record HorarioRequest(
    int DoctorId,
    DiaSemana DiaSemana,
    TimeSpan HoraInicio,
    TimeSpan HoraFin,
    int IntervaloMin,
    bool Activo = true);
