using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TurnosClinica.Domain.Interfaces;
using TurnosClinica.Infrastructure.Data;
using TurnosClinica.Infrastructure.Repositories;

namespace TurnosClinica.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfraestructura(
        this IServiceCollection services,
        string connectionString)
    {
        var serverVersion = new MySqlServerVersion(new Version(8, 0, 36));

        services.AddDbContext<ClinicaDbContext>(options =>
            options.UseMySql(connectionString, serverVersion));

        services.AddScoped<ITurnoRepository, TurnoRepository>();

        return services;
    }
}
