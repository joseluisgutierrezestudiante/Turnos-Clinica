using TurnosClinica.Domain.Common;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Domain.Entities;

public class Paciente : BaseEntity
{
    public int? UserId { get; set; }

    public User? User { get; set; }

    public string NumeroHistoria { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? Apellidos { get; set; }

    public DateTime? FechaNacimiento { get; set; }

    public Genero Genero { get; set; } = Genero.NO_ESPECIFICADO;

    public string? Telefono { get; set; }

    public string? Email { get; set; }

    public string? ObraSocial { get; set; }

    public string? Alergias { get; set; }

    public string? Notas { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<Turno> Turnos { get; set; } = new List<Turno>();
}
