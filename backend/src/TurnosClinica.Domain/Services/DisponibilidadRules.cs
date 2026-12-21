using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;

namespace TurnosClinica.Domain.Services;

public static class DisponibilidadRules
{
    public static IReadOnlyList<TimeSpan> CalcularSlots(
        DateTime fecha,
        IEnumerable<Horario> horarios,
        IEnumerable<Ausencia> ausencias,
        IEnumerable<Turno> turnosOcupados,
        int duracionMin,
        DateTime ahora)
    {
        if (duracionMin <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(duracionMin), "La duración debe ser mayor que cero.");
        }

        var dia = AgendaRules.DiaDeSemana(fecha);
        var slots = new SortedSet<TimeSpan>();

        foreach (var horario in horarios.Where(h => h.Activo && (int)h.DiaSemana == dia))
        {
            foreach (var slot in AgendaRules.GenerarSlots(horario.HoraInicio, horario.HoraFin, horario.IntervaloMin))
            {
                var inicio = fecha.Date + slot;
                var fin = inicio.AddMinutes(duracionMin);

                if (!AgendaRules.DentroDeFranja(inicio, fin, horario.HoraInicio, horario.HoraFin)
                    || !AgendaRules.EsFuturo(inicio, ahora, TimeSpan.Zero)
                    || ausencias.Any(a => a.Estado == EstadoAusencia.APROBADA
                                          && AgendaRules.Solapan(inicio, fin, a.Desde, a.Hasta))
                    || turnosOcupados.Any(t => t.Estado != EstadoTurno.CANCELADA
                                               && AgendaRules.Solapan(inicio, fin, t.FechaInicio, t.FechaFin)))
                {
                    continue;
                }

                slots.Add(slot);
            }
        }

        return slots.ToList();
    }
}
