using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using TurnosClinica.Api.Authorization;
using TurnosClinica.Api.Options;

namespace TurnosClinica.Api.Extensions;

public static class AuthExtensions
{
    public static IServiceCollection AddAutenticacion(
        this IServiceCollection services,
        IConfiguration configuracion)
    {
        var jwt = configuracion.GetSection(JwtOptions.Seccion).Get<JwtOptions>()
                  ?? throw new InvalidOperationException("Falta la sección 'Jwt' en la configuración.");

        if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key no está definida (mínimo 32 caracteres). Configúrala con: " +
                "dotnet user-secrets set \"Jwt:Key\" \"<valor>\"");
        }

        services.Configure<JwtOptions>(configuracion.GetSection(JwtOptions.Seccion));

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(opciones =>
            {
                opciones.MapInboundClaims = false;

                opciones.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };

                opciones.Events = new JwtBearerEvents
                {
                    OnChallenge = contexto =>
                    {
                        contexto.HandleResponse();

                        return contexto.Response.HasStarted
                            ? Task.CompletedTask
                            : EscribirProblemaAsync(
                                contexto.Response,
                                StatusCodes.Status401Unauthorized,
                                "No autenticado",
                                "Falta el token de acceso o es inválido.",
                                "NO_AUTENTICADO");
                    },
                    OnForbidden = contexto => EscribirProblemaAsync(
                        contexto.Response,
                        StatusCodes.Status403Forbidden,
                        "No autorizado",
                        "No tiene permisos para realizar esta acción.",
                        "NO_AUTORIZADO")
                };
            });

        services.AddAuthorization(opciones =>
        {
            opciones.AddPolicy(Politicas.Admin, politica =>
                politica.RequireRole(nameof(Domain.Enums.Rol.ADMIN)));

            opciones.AddPolicy(Politicas.Staff, politica =>
                politica.RequireRole(
                    nameof(Domain.Enums.Rol.ADMIN),
                    nameof(Domain.Enums.Rol.RECEPCION)));

            opciones.AddPolicy(Politicas.Clinica, politica =>
                politica.RequireRole(
                    nameof(Domain.Enums.Rol.ADMIN),
                    nameof(Domain.Enums.Rol.RECEPCION),
                    nameof(Domain.Enums.Rol.DOCTOR)));

            opciones.AddPolicy(Politicas.Agenda, politica =>
                politica.RequireRole(
                    nameof(Domain.Enums.Rol.ADMIN),
                    nameof(Domain.Enums.Rol.DOCTOR)));
        });

        return services;
    }

    private static Task EscribirProblemaAsync(
        HttpResponse respuesta,
        int status,
        string titulo,
        string detalle,
        string codigo)
    {
        respuesta.StatusCode = status;
        respuesta.ContentType = "application/problem+json";

        return respuesta.WriteAsJsonAsync(new ProblemDetails
        {
            Type = $"https://httpstatuses.com/{status}",
            Status = status,
            Title = titulo,
            Detail = detalle,
            Extensions = { ["errorCode"] = codigo }
        });
    }
}
