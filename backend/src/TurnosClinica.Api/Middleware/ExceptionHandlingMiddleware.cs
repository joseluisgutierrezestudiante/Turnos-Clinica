using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TurnosClinica.Domain.Exceptions;

namespace TurnosClinica.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _siguiente;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _entorno;

    public ExceptionHandlingMiddleware(
        RequestDelegate siguiente,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment entorno)
    {
        _siguiente = siguiente;
        _logger = logger;
        _entorno = entorno;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await _siguiente(contexto);
        }
        catch (Exception excepcion)
        {
            await ManejarAsync(contexto, excepcion);
        }
    }

    private async Task ManejarAsync(HttpContext contexto, Exception excepcion)
    {
        var (status, codigo, titulo) = Clasificar(excepcion);

        if (status >= 500)
        {
            _logger.LogError(excepcion, "Error no controlado al procesar {Metodo} {Ruta}",
                contexto.Request.Method, contexto.Request.Path);
        }
        else
        {
            _logger.LogWarning(excepcion, "Rechazo de negocio: {Codigo}", codigo);
        }

        contexto.Response.StatusCode = status;
        contexto.Response.ContentType = "application/problem+json";

        var esPublico = status < 500 || _entorno.IsDevelopment();

        var problema = new Dictionary<string, object?>
        {
            ["type"] = $"https://httpstatuses.com/{status}",
            ["status"] = status,
            ["title"] = titulo,
            ["detail"] = esPublico
                ? excepcion.Message
                : "Se produjo un error inesperado. Intente de nuevo o contacte al administrador.",
            ["errorCode"] = codigo,
            ["traceId"] = contexto.TraceIdentifier
        };

        if (status is >= 400 and < 500)
        {
            problema["errors"] = new[] { excepcion.Message };
        }

        await contexto.Response.WriteAsync(JsonSerializer.Serialize(problema, Json));
    }

    private static (int status, string codigo, string titulo) Clasificar(Exception e) => e switch
    {
        DominioException d => (d.StatusCode, d.Codigo, TituloDe(d.StatusCode)),
        DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "CONCURRENCIA",
            "El registro fue modificado por otro usuario. Recargue e intente de nuevo."),
        DbUpdateException u when EsDuplicado(u) => (StatusCodes.Status409Conflict, "DUPLICADO",
            "Ya existe un registro con esos datos."),
        DbUpdateException => (StatusCodes.Status400BadRequest, "ERROR_PERSISTENCIA",
            "No se pudo guardar el cambio."),
        BadHttpRequestException b => (StatusCodes.Status400BadRequest, "PETICION_INVALIDA", b.Message),
        _ => (StatusCodes.Status500InternalServerError, "ERROR_INTERNO", "Error interno del servidor")
    };

    private static bool EsDuplicado(DbUpdateException excepcion) =>
        excepcion.InnerException is not null &&
        (excepcion.InnerException.Message.Contains("Duplicate entry", StringComparison.OrdinalIgnoreCase) ||
         excepcion.InnerException.Message.Contains("UNIQUE constraint", StringComparison.OrdinalIgnoreCase));

    private static string TituloDe(int status) => status switch
    {
        400 => "Validación fallida",
        401 => "No autenticado",
        403 => "No autorizado",
        404 => "Recurso no encontrado",
        409 => "Conflicto",
        429 => "Demasiadas peticiones",
        _ => "Error"
    };
}
