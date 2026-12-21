namespace TurnosClinica.Domain.Exceptions;

public sealed class NoAutorizadoException : DominioException
{
    public NoAutorizadoException(string mensaje = "No tiene permisos para realizar esta acción.")
        : base("NO_AUTORIZADO", mensaje)
    {
    }

    public override int StatusCode => 403;
}
