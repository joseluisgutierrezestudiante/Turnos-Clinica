using TurnosClinica.Domain.Common;

namespace TurnosClinica.Domain.Entities;

public class RefreshToken : BaseEntity
{
    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiraEn { get; set; }

    public DateTime? RevocadoEn { get; set; }

    public string? CreadoIp { get; set; }

    public string? ReemplazadoPorHash { get; set; }

    public bool EstaVigente => RevocadoEn is null && ExpiraEn > DateTime.UtcNow;
}
