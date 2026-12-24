using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;

namespace TurnosClinica.Api.Middleware;

public sealed class GlobalRateLimitMiddleware
{
    private const int Limite = 300;
    private static readonly TimeSpan Ventana = TimeSpan.FromMinutes(1);
    private static readonly ConcurrentDictionary<string, List<DateTime>> Huellas = new();

    private readonly RequestDelegate _siguiente;

    public GlobalRateLimitMiddleware(RequestDelegate siguiente)
    {
        _siguiente = siguiente;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        var clave = contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocido";
        var ahora = DateTime.UtcNow;

        var marcas = Huellas.AddOrUpdate(clave,
            _ => new List<DateTime> { ahora },
            (_, lista) =>
            {
                lock (lista)
                {
                    lista.RemoveAll(m => ahora - m > Ventana);
                    lista.Add(ahora);
                }
                return lista;
            });

        int cuenta;
        lock (marcas)
        {
            marcas.RemoveAll(m => ahora - m > Ventana);
            cuenta = marcas.Count;
        }

        if (cuenta > Limite)
        {
            contexto.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            contexto.Response.ContentType = "application/problem+json";

            await contexto.Response.WriteAsJsonAsync(new
            {
                type = "https://httpstatuses.com/429",
                status = StatusCodes.Status429TooManyRequests,
                title = "Demasiadas peticiones",
                detail = "Espere un momento antes de volver a intentar.",
                errorCode = "LIMITE_GLOBAL_EXCEDIDO"
            }, contexto.RequestAborted);

            return;
        }

        await _siguiente(contexto);
    }
}
