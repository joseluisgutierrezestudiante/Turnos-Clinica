using TurnosClinica.Domain.Entities;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;

namespace TurnosClinica.Tests.Domain;

public class TurnoTests
{
    [Fact]
    public void CambiarEstado_PendienteAConfirmada_MarcaConfirmadaEn()
    {
        var turno = Nuevo();

        turno.CambiarEstado(EstadoTurno.CONFIRMADA);

        Assert.Equal(EstadoTurno.CONFIRMADA, turno.Estado);
        Assert.NotNull(turno.ConfirmadaEn);
        Assert.Null(turno.FinalizadaEn);
    }

    [Fact]
    public void CambiarEstado_RecorridoCompleto_TerminaAtendida()
    {
        var turno = Nuevo();

        turno.CambiarEstado(EstadoTurno.CONFIRMADA);
        turno.CambiarEstado(EstadoTurno.EN_ATENCION);
        turno.CambiarEstado(EstadoTurno.ATENDIDA);

        Assert.Equal(EstadoTurno.ATENDIDA, turno.Estado);
        Assert.NotNull(turno.FinalizadaEn);
        Assert.False(turno.EstaActiva);
    }

    [Fact]
    public void CambiarEstado_CancelarSinMotivo_LanzaValidacion()
    {
        var turno = Nuevo();

        var ex = Assert.Throws<ValidacionException>(() => turno.CambiarEstado(EstadoTurno.CANCELADA));

        Assert.Equal("MOTIVO_REQUERIDO", ex.Codigo);
        Assert.Equal(EstadoTurno.PENDIENTE, turno.Estado);
    }

    [Fact]
    public void CambiarEstado_CancelarConMotivo_RegistraMotivoActorYFinalizacion()
    {
        var turno = Nuevo();

        turno.CambiarEstado(EstadoTurno.CANCELADA, "El paciente no puede asistir", actorId: 7);

        Assert.Equal(EstadoTurno.CANCELADA, turno.Estado);
        Assert.Equal("El paciente no puede asistir", turno.MotivoCancelacion);
        Assert.Equal(7, turno.CanceladoPorId);
        Assert.NotNull(turno.FinalizadaEn);
    }

    [Fact]
    public void CambiarEstado_TransicionInvalida_LanzaConflicto()
    {
        var turno = Nuevo(EstadoTurno.ATENDIDA);

        var ex = Assert.Throws<ConflictoException>(() => turno.CambiarEstado(EstadoTurno.CONFIRMADA));

        Assert.Equal("TRANSICION_INVALIDA", ex.Codigo);
        Assert.Equal(EstadoTurno.ATENDIDA, turno.Estado);
    }

    [Fact]
    public void CambiarEstado_AtendidaACancelada_LanzaConflicto()
    {
        var turno = Nuevo(EstadoTurno.ATENDIDA);

        var ex = Assert.Throws<ConflictoException>(() =>
            turno.CambiarEstado(EstadoTurno.CANCELADA, "motivo", 1));

        Assert.Equal("TRANSICION_INVALIDA", ex.Codigo);
        Assert.Equal(EstadoTurno.ATENDIDA, turno.Estado);
    }

    [Theory]
    [InlineData(EstadoTurno.PENDIENTE, EstadoTurno.CONFIRMADA, true)]
    [InlineData(EstadoTurno.PENDIENTE, EstadoTurno.CANCELADA, true)]
    [InlineData(EstadoTurno.PENDIENTE, EstadoTurno.EN_ATENCION, false)]
    [InlineData(EstadoTurno.PENDIENTE, EstadoTurno.ATENDIDA, false)]
    [InlineData(EstadoTurno.CONFIRMADA, EstadoTurno.EN_ATENCION, true)]
    [InlineData(EstadoTurno.CONFIRMADA, EstadoTurno.NO_ASISTIO, true)]
    [InlineData(EstadoTurno.CONFIRMADA, EstadoTurno.ATENDIDA, false)]
    [InlineData(EstadoTurno.EN_ATENCION, EstadoTurno.ATENDIDA, true)]
    [InlineData(EstadoTurno.EN_ATENCION, EstadoTurno.NO_ASISTIO, false)]
    [InlineData(EstadoTurno.ATENDIDA, EstadoTurno.CONFIRMADA, false)]
    [InlineData(EstadoTurno.CANCELADA, EstadoTurno.PENDIENTE, false)]
    [InlineData(EstadoTurno.NO_ASISTIO, EstadoTurno.EN_ATENCION, false)]
    public void PuedeTransicionar_RespetalaMatrizDeEstados(
        EstadoTurno actual,
        EstadoTurno destino,
        bool esperado)
    {
        Assert.Equal(esperado, Turno.PuedeTransicionar(actual, destino));
    }

    [Theory]
    [InlineData(EstadoTurno.PENDIENTE, true)]
    [InlineData(EstadoTurno.CONFIRMADA, true)]
    [InlineData(EstadoTurno.EN_ATENCION, true)]
    [InlineData(EstadoTurno.ATENDIDA, false)]
    [InlineData(EstadoTurno.CANCELADA, false)]
    [InlineData(EstadoTurno.NO_ASISTIO, false)]
    public void EstaActiva_SoloEstadosAbiertos(EstadoTurno estado, bool esperado)
    {
        Assert.Equal(esperado, Nuevo(estado).EstaActiva);
    }

    [Theory]
    [InlineData(8, 30, 9, 0, false)]
    [InlineData(9, 30, 10, 0, false)]
    [InlineData(9, 0, 9, 30, true)]
    [InlineData(8, 0, 10, 0, true)]
    [InlineData(9, 15, 9, 45, true)]
    public void Solapa_DetectaSuperposicionRespetandoBordes(
        int horaInicio, int minInicio, int horaFin, int minFin, bool esperado)
    {
        var turno = Nuevo();
        var inicio = new DateTime(2026, 1, 10, horaInicio, minInicio, 0);
        var fin = new DateTime(2026, 1, 10, horaFin, minFin, 0);

        Assert.Equal(esperado, turno.Solapa(inicio, fin));
    }

    [Fact]
    public void Reprogramar_TurnoActivo_CambiaFechaYVuelveAPendiente()
    {
        var turno = Nuevo();
        turno.CambiarEstado(EstadoTurno.CONFIRMADA);

        var nuevoInicio = new DateTime(2026, 2, 10, 15, 0, 0);
        turno.Reprogramar(nuevoInicio, nuevoInicio.AddMinutes(30));

        Assert.Equal(nuevoInicio, turno.FechaInicio);
        Assert.Equal(nuevoInicio.AddMinutes(30), turno.FechaFin);
        Assert.Equal(EstadoTurno.PENDIENTE, turno.Estado);
        Assert.Null(turno.ConfirmadaEn);
    }

    [Fact]
    public void Reprogramar_TurnoTerminado_LanzaConflicto()
    {
        var turno = Nuevo(EstadoTurno.ATENDIDA);

        var ex = Assert.Throws<ConflictoException>(() =>
            turno.Reprogramar(new DateTime(2026, 2, 10, 15, 0, 0), new DateTime(2026, 2, 10, 15, 30, 0)));

        Assert.Equal("TURNO_NO_ACTIVO", ex.Codigo);
    }

    [Fact]
    public void Reprogramar_RangoInvalido_LanzaValidacion()
    {
        var turno = Nuevo();
        var inicio = new DateTime(2026, 2, 10, 15, 0, 0);

        var ex = Assert.Throws<ValidacionException>(() => turno.Reprogramar(inicio, inicio));

        Assert.Equal("RANGO_INVALIDO", ex.Codigo);
    }

    private static Turno Nuevo(EstadoTurno estado = EstadoTurno.PENDIENTE) => new()
    {
        Estado = estado,
        FechaInicio = new DateTime(2026, 1, 10, 9, 0, 0),
        FechaFin = new DateTime(2026, 1, 10, 9, 30, 0)
    };
}
