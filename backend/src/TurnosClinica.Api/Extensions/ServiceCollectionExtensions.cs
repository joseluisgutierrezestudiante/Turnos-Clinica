using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using TurnosClinica.Infrastructure;

namespace TurnosClinica.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddServiciosApi(
        this IServiceCollection services,
        IConfiguration configuracion)
    {
        services.AddControllers(opciones => opciones.Filters.Add(new AuthorizeFilter()))
            .AddJsonOptions(opciones =>
                opciones.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddOpenApi();
        services.AddHttpContextAccessor();

        services.AddAutenticacion(configuracion);

        var origenes = configuracion.GetSection("Cors:Origenes").Get<string[]>() ?? [];
        services.AddCors(opciones => opciones.AddPolicy("Frontend", politica => politica
            .WithOrigins(origenes)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

        services.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opciones.OnRejected = async (contexto, ct) =>
            {
                var respuesta = contexto.HttpContext.Response;
                respuesta.ContentType = "application/problem+json";

                await respuesta.WriteAsJsonAsync(new ProblemDetails
                {
                    Type = "https://httpstatuses.com/429",
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Demasiadas peticiones",
                    Detail = "Espere un momento antes de volver a intentar.",
                    Extensions = { ["errorCode"] = "DEMASIADAS_PETICIONES" }
                }, ct);
            };
            opciones.AddPolicy("login", contexto =>
                RateLimitPartition.GetFixedWindowLimiter(
                    contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
        });

        var cadena = configuracion.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(cadena))
        {
            throw new InvalidOperationException(
                "Falta ConnectionStrings:Default. Configúrala con user-secrets o la variable de entorno ConnectionStrings__Default.");
        }

        services.AddInfraestructura(cadena);
        services.AddValidadores();
        services.AddServiciosAplicacion();

        return services;
    }

    private static IServiceCollection AddValidadores(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<Program>();
        return services;
    }

    private static IServiceCollection AddServiciosAplicacion(this IServiceCollection services)
    {
        services.AddScoped<Services.TokenService>();
        services.AddScoped<Services.AuthService>();
        services.AddScoped<Services.TurnosService>();
        return services;
    }
}
