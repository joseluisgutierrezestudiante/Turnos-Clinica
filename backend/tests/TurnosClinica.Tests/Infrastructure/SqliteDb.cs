using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TurnosClinica.Infrastructure.Data;

namespace TurnosClinica.Tests.Infrastructure;

internal sealed class SqliteDb : IDisposable
{
    private readonly SqliteConnection _conexion;

    public ClinicaDbContext Db { get; }

    public SqliteDb()
    {
        _conexion = new SqliteConnection("DataSource=:memory:");
        _conexion.Open();

        Db = new ClinicaDbContext(
            new DbContextOptionsBuilder<ClinicaDbContext>()
                .UseSqlite(_conexion)
                .Options);

        Db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Db.Dispose();
        _conexion.Dispose();
    }
}
