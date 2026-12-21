using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Domain.Services;

public static class AgendaRules
{
    public static IReadOnlyList<TimeSpan> GenerarSlots(
        TimeSpan inicio,
        TimeSpan fin,
        int intervaloMin)
    {
        if (intervaloMin <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(intervaloMin), "El intervalo debe ser mayor que cero.");
        }

        if (fin <= inicio)
        {
            return [];
        }

        var slots = new List<TimeSpan>();
        var intervalo = TimeSpan.FromMinutes(intervaloMin);

        for (var t = inicio; t < fin; t += intervalo)
        {
            slots.Add(t);
        }

        return slots;
    }

    public static bool DentroDeFranja(DateTime inicio, DateTime fin, TimeSpan desde, TimeSpan hasta)
    {
        var hInicio = inicio.TimeOfDay;
        var hFin = fin.TimeOfDay;

        return fin.Date == inicio.Date
               && hInicio >= desde
               && hFin <= hasta
               && hFin > hInicio;
    }

    public static bool Solapan(DateTime aInicio, DateTime aFin, DateTime bInicio, DateTime bFin) =>
        aInicio < bFin && aFin > bInicio;

    public static bool EsFuturo(DateTime inicio, DateTime ahora, TimeSpan margen) =>
        inicio >= ahora - margen;

    public static bool ContenidoEnJornada(Turno turno, IEnumerable<Horario> horariosDelDia) =>
        horariosDelDia.Any(h =>
            h.Activo &&
            DentroDeFranja(turno.FechaInicio, turno.FechaFin, h.HoraInicio, h.HoraFin));

    public static int DiaDeSemana(DateTime fecha) => ((int)fecha.DayOfWeek + 6) % 7;
}
