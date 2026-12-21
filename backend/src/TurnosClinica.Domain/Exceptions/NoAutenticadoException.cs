namespace TurnosClinica.Domain.Exceptions;

public sealed class NoAutenticadoException : DominioException
{
    public NoAutenticadoException(string mensaje = "Credenciales inválidas.")
        : base("NO_AUTENTICADO", mensaje)
    {
    }

    public override int StatusCode => 401;
}
