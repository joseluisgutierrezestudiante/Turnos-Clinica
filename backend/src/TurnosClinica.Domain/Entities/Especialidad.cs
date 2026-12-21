using TurnosClinica.Domain.Common;

namespace TurnosClinica.Domain.Entities;

public class Especialidad : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<Doctor> Doctores { get; set; } = new List<Doctor>();

    public ICollection<Servicio> Servicios { get; set; } = new List<Servicio>();
}
