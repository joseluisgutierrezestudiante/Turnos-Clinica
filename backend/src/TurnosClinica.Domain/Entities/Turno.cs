using TurnosClinica.Domain.Common;
using TurnosClinica.Domain.Enums;
using TurnosClinica.Domain.Exceptions;

namespace TurnosClinica.Domain.Entities;

public class Turno : BaseEntity
{
    private static readonly Dictionary<EstadoTurno, EstadoTurno[]> Transiciones = new()
    {
        [EstadoTurno.PENDIENTE] = [EstadoTurno.CONFIRMADA, EstadoTurno.CANCELADA],
        [EstadoTurno.CONFIRMADA] = [EstadoTurno.EN_ATENCION, EstadoTurno.CANCELADA, EstadoTurno.NO_ASISTIO],
        [EstadoTurno.EN_ATENCION] = [EstadoTurno.ATENDIDA, EstadoTurno.CANCELADA],
        [EstadoTurno.ATENDIDA] = [],
        [EstadoTurno.CANCELADA] = [],
        [EstadoTurno.NO_ASISTIO] = []
    };

    public string Codigo { get; set; } = string.Empty;

    public int PacienteId { get; set; }

    public Paciente Paciente { get; set; } = null!;

    public int DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public int ServicioId { get; set; }

    public Servicio Servicio { get; set; } = null!;

    public int? ConsultorioId { get; set; }

    public Consultorio? Consultorio { get; set; }

    public DateTime FechaInicio { get; set; }

    public DateTime FechaFin { get; set; }

    public EstadoTurno Estado { get; set; } = EstadoTurno.PENDIENTE;

    public string? MotivoConsulta { get; set; }

    public string? Notas { get; set; }

    public string? MotivoCancelacion { get; set; }

    public int? CanceladoPorId { get; set; }

    public User? CanceladoPor { get; set; }

    public int? CreadoPorId { get; set; }

    public User? CreadoPor { get; set; }

    public DateTime? ConfirmadaEn { get; set; }

    public DateTime? FinalizadaEn { get; set; }

    public bool EstaActiva =>
        Estado is EstadoTurno.PENDIENTE or EstadoTurno.CONFIRMADA or EstadoTurno.EN_ATENCION;

    public static bool PuedeTransicionar(EstadoTurno actual, EstadoTurno destino) =>
        Transiciones[actual].Contains(destino);

    public void CambiarEstado(EstadoTurno destino, string? motivoCancelacion = null, int? actorId = null)
    {
        if (!PuedeTransicionar(Estado, destino))
        {
            throw new ConflictoException(
                $"No se puede pasar de «{Estado}» a «{destino}».",
                "TRANSICION_INVALIDA");
        }

        if (destino == EstadoTurno.CANCELADA && string.IsNullOrWhiteSpace(motivoCancelacion))
        {
            throw new ValidacionException("Debe indicar el motivo de la cancelación.", "MOTIVO_REQUERIDO");
        }

        if (destino == EstadoTurno.CANCELADA)
        {
            CanceladoPorId = actorId;
            MotivoCancelacion = motivoCancelacion;
        }

        if (destino == EstadoTurno.CONFIRMADA)
        {
            ConfirmadaEn = DateTime.UtcNow;
        }

        if (destino is EstadoTurno.ATENDIDA or EstadoTurno.NO_ASISTIO or EstadoTurno.CANCELADA)
        {
            FinalizadaEn = DateTime.UtcNow;
        }

        Estado = destino;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Reprogramar(DateTime inicio, DateTime fin)
    {
        if (!EstaActiva)
        {
            throw new ConflictoException("Solo se puede reprogramar un turno activo.", "TURNO_NO_ACTIVO");
        }

        if (fin <= inicio)
        {
            throw new ValidacionException("La fecha de fin debe ser posterior al inicio.", "RANGO_INVALIDO");
        }

        FechaInicio = inicio;
        FechaFin = fin;
        Estado = EstadoTurno.PENDIENTE;
        ConfirmadaEn = null;
        FinalizadaEn = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool Solapa(DateTime inicio, DateTime fin) =>
        FechaInicio < fin && FechaFin > inicio;
}
