namespace TurnosClinica.Domain.Enums;

public enum TipoNotificacion
{
    TURNO_CREADO = 0,
    TURNO_CONFIRMADO = 1,
    TURNO_MODIFICADO = 2,
    TURNO_CANCELADO = 3,
    TURNO_RECORDATORIO = 4,
    AUSENCIA_SOLICITADA = 5,
    AUSENCIA_APROBADA = 6,
    AUSENCIA_RECHAZADA = 7,
    SISTEMA = 8
}
