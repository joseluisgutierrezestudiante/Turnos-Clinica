using TurnosClinica.Domain.Common;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Domain.Entities;

public class Ausencia : BaseEntity
{
    public int DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public DateTime Desde { get; set; }

    public DateTime Hasta { get; set; }

    public TipoAusencia Tipo { get; set; }

    public string? Motivo { get; set; }

    public EstadoAusencia Estado { get; set; } = EstadoAusencia.PENDIENTE;

    public int? AprobadaPorId { get; set; }

    public User? AprobadaPor { get; set; }
}
