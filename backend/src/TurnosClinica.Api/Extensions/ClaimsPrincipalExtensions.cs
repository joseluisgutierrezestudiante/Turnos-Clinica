using System.Security.Claims;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int UsuarioId(this ClaimsPrincipal principal) =>
        int.Parse(principal.FindFirst("sub")?.Value ?? throw new InvalidOperationException("Token sin claim 'sub'."));

    public static Rol Rol(this ClaimsPrincipal principal) =>
        Enum.Parse<Rol>(principal.FindFirst("role")?.Value ?? throw new InvalidOperationException("Token sin claim 'role'."));

    public static int? DoctorId(this ClaimsPrincipal principal) =>
        int.TryParse(principal.FindFirst("doctorId")?.Value, out var id) ? id : null;

    public static int? PacienteId(this ClaimsPrincipal principal) =>
        int.TryParse(principal.FindFirst("pacienteId")?.Value, out var id) ? id : null;
}
