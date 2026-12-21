using TurnosClinica.Domain.Common;

namespace TurnosClinica.Domain.Entities;

public class Servicio : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public int? EspecialidadId { get; set; }

    public Especialidad? Especialidad { get; set; }

    public int DuracionMin { get; set; }

    public decimal Precio { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<Turno> Turnos { get; set; } = new List<Turno>();
}
