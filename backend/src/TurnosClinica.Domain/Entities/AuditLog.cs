using TurnosClinica.Domain.Common;

namespace TurnosClinica.Domain.Entities;

public class AuditLog : BaseEntity
{
    public int? UserId { get; set; }

    public User? User { get; set; }

    public string Accion { get; set; } = string.Empty;

    public string Entidad { get; set; } = string.Empty;

    public string? EntidadId { get; set; }

    public string? Detalle { get; set; }
}
