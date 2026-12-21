namespace TurnosClinica.Api.Dtos.Auth;

public sealed record UsuarioSesionDto(
    int Id,
    string Nombre,
    string Email,
    string Rol,
    int? DoctorId,
    int? PacienteId);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiraEn,
    UsuarioSesionDto Usuario);
