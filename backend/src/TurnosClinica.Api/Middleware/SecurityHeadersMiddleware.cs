using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Http;

namespace TurnosClinica.Api.Middleware;

public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _siguiente;
    private readonly bool _produccion;

    public SecurityHeadersMiddleware(RequestDelegate siguiente, IHostEnvironment entorno)
    {
        _siguiente = siguiente;
        _produccion = !entorno.IsDevelopment();
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        contexto.Response.OnStarting(() =>
        {
            var encabezados = contexto.Response.Headers;

            encabezados["X-Content-Type-Options"] = "nosniff";
            encabezados["X-Frame-Options"] = "DENY";
            encabezados["Referrer-Policy"] = "strict-origin-when-cross-origin";
            encabezados["Permissions-Policy"] =
                "geolocation=(), microphone=(), camera=(), payment=(), usb=(), magnetometer=(), gyroscope=()";

            if (_produccion && contexto.Request.IsHttps)
            {
                encabezados["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
            }

            if (_produccion)
            {
                encabezados["Content-Security-Policy"] =
                    "default-src 'self'; " +
                    "script-src 'self'; " +
                    "style-src 'self' https://fonts.googleapis.com; " +
                    "font-src 'self' https://fonts.gstatic.com; " +
                    "img-src 'self' data:; " +
                    "connect-src 'self'; " +
                    "frame-ancestors 'none'; " +
                    "base-uri 'self'; " +
                    "form-action 'self';";
            }

            return Task.CompletedTask;
        });

        await _siguiente(contexto);
    }
}
