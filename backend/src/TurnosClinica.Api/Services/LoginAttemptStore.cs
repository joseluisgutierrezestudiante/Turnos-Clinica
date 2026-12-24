using System.Collections.Concurrent;

namespace TurnosClinica.Api.Services;

public sealed class LoginAttemptStore
{
    private sealed record Intento(int Fallos, DateTime? BloqueadoHasta);

    private static readonly ConcurrentDictionary<string, Intento> Intentos = new();

    public bool EstaBloqueado(string clave, DateTime ahora, out TimeSpan restante)
    {
        restante = TimeSpan.Zero;

        if (!Intentos.TryGetValue(clave, out var intento))
        {
            return false;
        }

        if (intento.BloqueadoHasta is { } hasta && ahora < hasta)
        {
            restante = hasta - ahora;
            return true;
        }

        return false;
    }

    public void RegistrarFallo(string clave, DateTime ahora, int maximoFallos, TimeSpan bloqueo)
    {
        Intentos.AddOrUpdate(clave,
            _ => new Intento(1, null),
            (_, existente) =>
            {
                var fallos = existente.Fallos + 1;
                var bloqueadoHasta = fallos >= maximoFallos ? ahora.Add(bloqueo) : existente.BloqueadoHasta;
                return new Intento(fallos, bloqueadoHasta);
            });
    }

    public void Reiniciar(string clave) => Intentos.TryRemove(clave, out _);
}
