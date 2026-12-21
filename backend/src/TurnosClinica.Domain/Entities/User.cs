using TurnosClinica.Domain.Common;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Domain.Entities;

public class User : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Telefono { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    public Rol Rol { get; set; }

    public bool Activo { get; set; } = true;

    public DateTime? UltimoAcceso { get; set; }

    public Doctor? Doctor { get; set; }

    public Paciente? Paciente { get; set; }

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();

    public ICollection<Notificacion> Notificaciones { get; set; } = new List<Notificacion>();
}
