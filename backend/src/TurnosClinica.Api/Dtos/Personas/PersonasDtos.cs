using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Api.Dtos.Personas;

public sealed record UsuarioDto(
    int Id,
    string Nombre,
    string Email,
    string? Telefono,
    Rol Rol,
    bool Activo,
    DateTime? UltimoAcceso,
    DateTime CreatedAt);

public sealed record UsuarioRequest(
    string Nombre,
    string Email,
    string? Telefono,
    Rol Rol,
    string Password);

public sealed record UsuarioUpdateRequest(
    string Nombre,
    string Email,
    string? Telefono,
    bool Activo);

public sealed record CambiarPasswordRequest(string Password);

public sealed record DoctorDto(
    int Id,
    int UserId,
    string Nombre,
    string Email,
    string? Telefono,
    int? EspecialidadId,
    string? Especialidad,
    string? Matricula,
    bool Activo);

public sealed record DoctorRequest(
    string Nombre,
    string Email,
    string? Telefono,
    int? EspecialidadId,
    string? Matricula,
    string? Password,
    bool Activo = true);

public sealed record PacienteDto(
    int Id,
    int? UserId,
    string NumeroHistoria,
    string Nombre,
    string? Apellidos,
    DateTime? FechaNacimiento,
    Genero Genero,
    string? Telefono,
    string? Email,
    string? ObraSocial,
    string? Alergias,
    string? Notas,
    bool Activo);

public sealed record PacienteRequest(
    string Nombre,
    string? Apellidos,
    DateTime? FechaNacimiento,
    Genero Genero,
    string? Telefono,
    string? Email,
    string? ObraSocial,
    string? Alergias,
    string? Notas);
