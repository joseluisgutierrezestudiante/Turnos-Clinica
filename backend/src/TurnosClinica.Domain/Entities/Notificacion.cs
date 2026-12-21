using TurnosClinica.Domain.Common;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Domain.Entities;

public class Notificacion : BaseEntity
{
    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public int? TurnoId { get; set; }

    public Turno? Turno { get; set; }

    public TipoNotificacion Tipo { get; set; } = TipoNotificacion.SISTEMA;

    public string Titulo { get; set; } = string.Empty;

    public string Mensaje { get; set; } = string.Empty;

    public bool Leida { get; set; }

    public DateTime? LeidaEn { get; set; }
}
