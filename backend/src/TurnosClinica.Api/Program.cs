using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Scalar.AspNetCore;
using Serilog;
using TurnosClinica.Api.Extensions;
using TurnosClinica.Api.Health;
using TurnosClinica.Api.Middleware;
using TurnosClinica.Api.Services;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((contexto, configuracion) => configuracion
        .ReadFrom.Configuration(contexto.Configuration)
        .Enrich.FromLogContext());

    builder.Services.Configure<ForwardedHeadersOptions>(opciones => opciones.ForwardedHeaders = ForwardedHeaders.All);
    builder.Services.AddSingleton<LoginAttemptStore>();

    builder.Services.AddServiciosApi(builder.Configuration);

    builder.Services.AddHealthChecks()
        .AddCheck<DatabaseHealthCheck>("mysql", tags: ["db"]);

    var app = builder.Build();

    app.UseForwardedHeaders();

    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
        app.UseHttpsRedirection();
    }

    app.UseMiddleware<ExceptionHandlingMiddleware>();
    app.UseMiddleware<SecurityHeadersMiddleware>();
    app.UseMiddleware<GlobalRateLimitMiddleware>();
    app.UseDefaultFiles();
    app.UseStaticFiles();
    app.UseCors();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();
    }

    app.MapControllers();
    app.MapFallbackToFile("index.html");

    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = async (contexto, reporte) =>
        {
            contexto.Response.ContentType = "application/json";

            await contexto.Response.WriteAsJsonAsync(new
            {
                status = reporte.Status.ToString(),
                checks = reporte.Entries.Select(e => new
                {
                    name = e.Key,
                    status = e.Value.Status.ToString(),
                    description = e.Value.Description,
                    durationMs = e.Value.Duration.TotalMilliseconds
                })
            });
        }
    });

    var runMigrations = string.Equals(
        Environment.GetEnvironmentVariable("RUN_MIGRATIONS"),
        "true",
        StringComparison.OrdinalIgnoreCase);

    if (args.Contains("--seed") || runMigrations)
    {
        await SeedRunner.EjecutarAsync(app.Services, app.Configuration);
        if (args.Contains("--seed")) return 0;
    }

    app.Run();
    return 0;
}
catch (HostAbortedException)
{
    throw;
}
catch (Exception ex)
{
    Log.Fatal(ex, "La API terminó de forma inesperada");
    return 1;
}
finally
{
    await Log.CloseAndFlushAsync();
}


public partial class Program { }
