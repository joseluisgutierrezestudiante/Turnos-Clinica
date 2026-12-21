using TurnosClinica.Domain.Common;

namespace TurnosClinica.Domain.Entities;

public class Doctor : BaseEntity
{
    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public int? EspecialidadId { get; set; }

    public Especialidad? Especialidad { get; set; }

    public string? Matricula { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<Horario> Horarios { get; set; } = new List<Horario>();

    public ICollection<Ausencia> Ausencias { get; set; } = new List<Ausencia>();

    public ICollection<Turno> Turnos { get; set; } = new List<Turno>();
}
