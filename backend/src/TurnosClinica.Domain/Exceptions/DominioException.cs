namespace TurnosClinica.Domain.Exceptions;

public abstract class DominioException : Exception
{
    protected DominioException(string codigo, string mensaje)
        : base(mensaje)
    {
        Codigo = codigo;
    }

    public string Codigo { get; }

    public virtual int StatusCode => 400;
}
