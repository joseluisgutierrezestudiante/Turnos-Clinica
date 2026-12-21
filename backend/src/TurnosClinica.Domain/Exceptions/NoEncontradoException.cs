namespace TurnosClinica.Domain.Exceptions;

public sealed class NoEncontradoException : DominioException
{
    public NoEncontradoException(string recurso, object? id = null)
        : base("RECURSO_NO_ENCONTRADO", id is null
            ? $"{recurso} no encontrado."
            : $"{recurso} {id} no encontrado.")
    {
    }

    public override int StatusCode => 404;
}
