using Microsoft.EntityFrameworkCore;
using TurnosClinica.Infrastructure.Data;
using TurnosClinica.Infrastructure.Data.Seed;

namespace TurnosClinica.Api.Services;

public static class SeedRunner
{
    public static async Task EjecutarAsync(IServiceProvider servicios, IConfiguration configuracion)
    {
        using var scope = servicios.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<ClinicaDbContext>();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("Semilla");

        await db.Database.MigrateAsync();

        var seccion = configuracion.GetSection("Semilla");

        var opciones = new SemillaOpciones(
            seccion["ClaveAdmin"] ?? "Admin123*",
            seccion["ClaveDoctor"] ?? "Doctor123*",
            seccion["ClaveRecepcion"] ?? "Recepcion123*",
            seccion["ClavePaciente"] ?? "Paciente123*");

        await SeedData.EjecutarAsync(db, opciones, logger);
    }
}
