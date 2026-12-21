using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Services;

namespace TurnosClinica.Tests.Domain;

public class DisponibilidadRulesTests
{
    private static readonly DateTime Lunes = new(2026, 3, 2);
    private static readonly DateTime Ahora = new(2026, 3, 2, 8, 0, 0);

    [Fact]
    public void CalcularSlots_JornadaSinBloqueos_DevuelveTodosLosSlots()
    {
        var slots = DisponibilidadRules.CalcularSlots(
            Lunes, [Horario()], [], [], duracionMin: 30, Ahora);

        Assert.Equal(6, slots.Count);
        Assert.Equal(TimeSpan.FromHours(9), slots[0]);
        Assert.Equal(new TimeSpan(11, 30, 0), slots[^1]);
    }

    [Fact]
    public void CalcularSlots_TurnoOcupado_ExcluyeEseSlot()
    {
        var ocupado = Turno(9, 0, 30, EstadoTurno.PENDIENTE);

        var slots = DisponibilidadRules.CalcularSlots(
            Lunes, [Horario()], [], [ocupado], duracionMin: 30, Ahora);

        Assert.DoesNotContain(TimeSpan.FromHours(9), slots);
        Assert.Contains(new TimeSpan(9, 30, 0), slots);
        Assert.Equal(5, slots.Count);
    }

    [Fact]
    public void CalcularSlots_TurnoCancelado_NoBloqueaElSlot()
    {
        var cancelado = Turno(9, 0, 30, EstadoTurno.CANCELADA);

        var slots = DisponibilidadRules.CalcularSlots(
            Lunes, [Horario()], [], [cancelado], duracionMin: 30, Ahora);

        Assert.Contains(TimeSpan.FromHours(9), slots);
    }

    [Fact]
    public void CalcularSlots_AusenciaAprobada_ExcluyeLosSlotsCubiertos()
    {
        var ausencia = new Ausencia
        {
            Desde = Lunes.AddHours(10),
            Hasta = Lunes.AddHours(11),
            Estado = EstadoAusencia.APROBADA
        };

        var slots = DisponibilidadRules.CalcularSlots(
            Lunes, [Horario()], [ausencia], [], duracionMin: 30, Ahora);

        Assert.DoesNotContain(new TimeSpan(10, 0, 0), slots);
        Assert.DoesNotContain(new TimeSpan(10, 30, 0), slots);
        Assert.Contains(new TimeSpan(11, 0, 0), slots);
        Assert.Equal(4, slots.Count);
    }

    [Fact]
    public void CalcularSlots_AusenciaPendiente_NoBloqueaSlots()
    {
        var ausencia = new Ausencia
        {
            Desde = Lunes.AddHours(10),
            Hasta = Lunes.AddHours(11),
            Estado = EstadoAusencia.PENDIENTE
        };

        var slots = DisponibilidadRules.CalcularSlots(
            Lunes, [Horario()], [ausencia], [], duracionMin: 30, Ahora);

        Assert.Equal(6, slots.Count);
    }

    [Fact]
    public void CalcularSlots_DuracionMayorQueIntervalo_DescartaSlotsQueNoEntran()
    {
        var slots = DisponibilidadRules.CalcularSlots(
            Lunes, [Horario()], [], [], duracionMin: 45, Ahora);

        Assert.Equal(5, slots.Count);
        Assert.Equal(new TimeSpan(11, 0, 0), slots[^1]);
    }

    [Fact]
    public void CalcularSlots_SlotsYaPasados_SeExcluyen()
    {
        var ahora = Lunes.AddHours(10).AddMinutes(15);

        var slots = DisponibilidadRules.CalcularSlots(
            Lunes, [Horario()], [], [], duracionMin: 30, ahora);

        Assert.Equal(3, slots.Count);
        Assert.Equal(new TimeSpan(10, 30, 0), slots[0]);
    }

    [Fact]
    public void CalcularSlots_DiaSinHorario_DevuelveVacio()
    {
        var martes = Lunes.AddDays(1);

        var slots = DisponibilidadRules.CalcularSlots(
            martes, [Horario()], [], [], duracionMin: 30, Ahora);

        Assert.Empty(slots);
    }

    [Fact]
    public void CalcularSlots_DuracionInvalida_LanzaExcepcion()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DisponibilidadRules.CalcularSlots(Lunes, [Horario()], [], [], duracionMin: 0, Ahora));
    }

    private static Horario Horario() => new()
    {
        DiaSemana = DiaSemana.LUNES,
        HoraInicio = TimeSpan.FromHours(9),
        HoraFin = TimeSpan.FromHours(12),
        IntervaloMin = 30,
        Activo = true
    };

    private static Turno Turno(int hora, int minuto, int duracionMin, EstadoTurno estado)
    {
        var inicio = Lunes.AddHours(hora).AddMinutes(minuto);
        return new Turno
        {
            FechaInicio = inicio,
            FechaFin = inicio.AddMinutes(duracionMin),
            Estado = estado
        };
    }
}
