using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Services;

namespace TurnosClinica.Tests.Domain;

public class AgendaRulesTests
{
    [Fact]
    public void GenerarSlots_FranjaDeUnaHoraConIntervalo20_GeneraTresSlots()
    {
        var slots = AgendaRules.GenerarSlots(TimeSpan.FromHours(9), TimeSpan.FromHours(10), 20);

        TimeSpan[] esperado = [TimeSpan.FromHours(9), new(9, 20, 0), new(9, 40, 0)];
        Assert.Equal(esperado, slots);
    }

    [Fact]
    public void GenerarSlots_IntervaloNoPositivo_LanzaExcepcion()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AgendaRules.GenerarSlots(TimeSpan.FromHours(9), TimeSpan.FromHours(10), 0));
    }

    [Fact]
    public void GenerarSlots_FinAnteriorAInicio_DevuelveVacio()
    {
        Assert.Empty(AgendaRules.GenerarSlots(TimeSpan.FromHours(10), TimeSpan.FromHours(9), 30));
    }

    [Fact]
    public void DentroDeFranja_TurnoExactamenteEnLosLimites_EsTrue()
    {
        var inicio = new DateTime(2026, 3, 2, 9, 0, 0);
        var fin = inicio.AddMinutes(30);

        Assert.True(AgendaRules.DentroDeFranja(inicio, fin, TimeSpan.FromHours(9), new TimeSpan(9, 30, 0)));
    }

    [Fact]
    public void DentroDeFranja_TurnoCruzaMedianoche_EsFalse()
    {
        var inicio = new DateTime(2026, 3, 2, 23, 45, 0);
        var fin = new DateTime(2026, 3, 3, 0, 15, 0);

        Assert.False(AgendaRules.DentroDeFranja(inicio, fin, TimeSpan.Zero, new TimeSpan(23, 59, 59)));
    }

    [Fact]
    public void DentroDeFranja_EmpiezaAntesDeLaFranja_EsFalse()
    {
        var inicio = new DateTime(2026, 3, 2, 8, 30, 0);
        var fin = new DateTime(2026, 3, 2, 9, 10, 0);

        Assert.False(AgendaRules.DentroDeFranja(inicio, fin, TimeSpan.FromHours(9), TimeSpan.FromHours(12)));
    }

    [Fact]
    public void DentroDeFranja_DuracionCero_EsFalse()
    {
        var inicio = new DateTime(2026, 3, 2, 10, 0, 0);

        Assert.False(AgendaRules.DentroDeFranja(inicio, inicio, TimeSpan.FromHours(9), TimeSpan.FromHours(12)));
    }

    [Fact]
    public void Solapan_TurnosQueSeTocan_EsFalse()
    {
        var aInicio = new DateTime(2026, 3, 2, 9, 0, 0);
        var aFin = new DateTime(2026, 3, 2, 9, 30, 0);

        Assert.False(AgendaRules.Solapan(aInicio, aFin, aFin, aFin.AddMinutes(30)));
    }

    [Fact]
    public void Solapan_TurnosParcialmenteSuperpuestos_EsTrue()
    {
        var aInicio = new DateTime(2026, 3, 2, 9, 0, 0);
        var aFin = new DateTime(2026, 3, 2, 10, 0, 0);

        Assert.True(AgendaRules.Solapan(aInicio, aFin, aInicio.AddMinutes(30), aFin.AddMinutes(30)));
    }

    [Fact]
    public void EsFuturo_ExactamenteEnElMargen_EsTrue()
    {
        var ahora = new DateTime(2026, 3, 2, 10, 0, 0);
        var margen = TimeSpan.FromMinutes(15);

        Assert.True(AgendaRules.EsFuturo(ahora - margen, ahora, margen));
    }

    [Fact]
    public void EsFuturo_FueraDelMargen_EsFalse()
    {
        var ahora = new DateTime(2026, 3, 2, 10, 0, 0);
        var margen = TimeSpan.FromMinutes(15);

        Assert.False(AgendaRules.EsFuturo(ahora - margen - TimeSpan.FromSeconds(1), ahora, margen));
    }

    [Fact]
    public void ContenidoEnJornada_HorarioActivoQueContieneElTurno_EsTrue()
    {
        var turno = Turno(9, 30, 30);
        var horarios = new[] { Horario(TimeSpan.FromHours(9), TimeSpan.FromHours(12), activo: true) };

        Assert.True(AgendaRules.ContenidoEnJornada(turno, horarios));
    }

    [Fact]
    public void ContenidoEnJornada_HorarioInactivo_EsFalse()
    {
        var turno = Turno(9, 30, 30);
        var horarios = new[] { Horario(TimeSpan.FromHours(9), TimeSpan.FromHours(12), activo: false) };

        Assert.False(AgendaRules.ContenidoEnJornada(turno, horarios));
    }

    [Fact]
    public void ContenidoEnJornada_NingunHorarioCubreElTurno_EsFalse()
    {
        var turno = Turno(13, 0, 30);
        var horarios = new[] { Horario(TimeSpan.FromHours(9), TimeSpan.FromHours(12), activo: true) };

        Assert.False(AgendaRules.ContenidoEnJornada(turno, horarios));
    }

    [Theory]
    [InlineData(2026, 3, 2, 0)]
    [InlineData(2026, 3, 7, 5)]
    [InlineData(2026, 3, 8, 6)]
    public void DiaDeSemana_LunesEsCeroYDomingoSeis(int anio, int mes, int dia, int esperado)
    {
        Assert.Equal(esperado, AgendaRules.DiaDeSemana(new DateTime(anio, mes, dia)));
    }

    private static Turno Turno(int hora, int minuto, int duracionMin)
    {
        var inicio = new DateTime(2026, 3, 2, hora, minuto, 0);
        return new Turno { FechaInicio = inicio, FechaFin = inicio.AddMinutes(duracionMin) };
    }

    private static Horario Horario(TimeSpan inicio, TimeSpan fin, bool activo) =>
        new() { HoraInicio = inicio, HoraFin = fin, Activo = activo };
}
