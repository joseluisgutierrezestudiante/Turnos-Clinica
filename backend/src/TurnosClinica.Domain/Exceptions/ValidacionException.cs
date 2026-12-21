namespace TurnosClinica.Domain.Exceptions;

public sealed class ValidacionException : DominioException
{
    public ValidacionException(string mensaje, string codigo = "VALIDACION_FALLIDA")
        : base(codigo, mensaje)
    {
    }

    public override int StatusCode => 400;
}
