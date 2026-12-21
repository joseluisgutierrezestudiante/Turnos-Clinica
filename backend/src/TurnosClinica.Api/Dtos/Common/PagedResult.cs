namespace TurnosClinica.Api.Dtos.Common;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Pagina, int Tamano)
{
    public int Paginas => Tamano == 0 ? 0 : (int)Math.Ceiling(Total / (double)Tamano);
}

public static class Paginacion
{
    public static (int Pagina, int Tamano, int Saltar) Normalizar(int pagina, int tamano, int maximo = 100)
    {
        var p = Math.Max(pagina, 1);
        var t = Math.Clamp(tamano, 1, maximo);
        return (p, t, (p - 1) * t);
    }
}
