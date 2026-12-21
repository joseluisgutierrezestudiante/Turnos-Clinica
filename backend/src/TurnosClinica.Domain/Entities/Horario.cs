using TurnosClinica.Domain.Common;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Domain.Entities;

public class Horario : BaseEntity
{
    public int DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public DiaSemana DiaSemana { get; set; }

    public TimeSpan HoraInicio { get; set; }

    public TimeSpan HoraFin { get; set; }

    public int IntervaloMin { get; set; } = 30;

    public bool Activo { get; set; } = true;
}
