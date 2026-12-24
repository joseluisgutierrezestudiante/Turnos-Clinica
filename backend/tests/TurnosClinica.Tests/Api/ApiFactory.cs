using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Tests.Api;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public ApiFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", "Data Source=:memory:");
        builder.UseSetting("Jwt:Key", "clave-de-pruebas-super-secreta-1234567890");
        builder.UseSetting("Jwt:Issuer", "TurnosClinica");
        builder.UseSetting("Jwt:Audience", "TurnosClinicaFrontend");
        builder.UseSetting("Jwt:AccessTokenMinutes", "60");
        builder.UseSetting("Jwt:RefreshTokenDays", "7");
        builder.UseSetting("RUN_MIGRATIONS", "false");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<ClinicaDbContext>));
            services.RemoveAll(typeof(ClinicaDbContext));
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<ClinicaDbContext>));

            services.AddDbContext<ClinicaDbContext>((sp, options) =>
            {
                options.UseSqlite(_connection);
            });
        });
    }

    public async Task ResetDbAsync(Func<ClinicaDbContext, Task>? seed = null)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ClinicaDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
        if (seed is not null)
        {
            await seed(db);
            await db.SaveChangesAsync();
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}
