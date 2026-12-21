namespace TurnosClinica.Domain.Exceptions;

public sealed class ConflictoException : DominioException
{
    public ConflictoException(string mensaje, string codigo = "CONFLICTO")
        : base(codigo, mensaje)
    {
    }

    public override int StatusCode => 409;
}
