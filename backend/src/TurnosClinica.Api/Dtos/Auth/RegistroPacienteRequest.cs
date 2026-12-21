namespace TurnosClinica.Api.Dtos.Auth;

public sealed record RegistroPacienteRequest(
    string Nombre,
    string Apellidos,
    string Email,
    string Password,
    string? Telefono,
    DateTime? FechaNacimiento,
    string? ObraSocial);
