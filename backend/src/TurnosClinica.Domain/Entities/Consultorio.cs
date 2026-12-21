using TurnosClinica.Domain.Common;

namespace TurnosClinica.Domain.Entities;

public class Consultorio : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;

    public string? Piso { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<Turno> Turnos { get; set; } = new List<Turno>();
}
