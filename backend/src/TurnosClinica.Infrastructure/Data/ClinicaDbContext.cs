using Microsoft.EntityFrameworkCore;
using TurnosClinica.Domain.Common;

namespace TurnosClinica.Infrastructure.Data;

public class ClinicaDbContext : DbContext
{
    public ClinicaDbContext(DbContextOptions<ClinicaDbContext> options)
        : base(options)
    {
    }

    public DbSet<Domain.Entities.User> Usuarios => Set<Domain.Entities.User>();

    public DbSet<Domain.Entities.Especialidad> Especialidades => Set<Domain.Entities.Especialidad>();

    public DbSet<Domain.Entities.Consultorio> Consultorios => Set<Domain.Entities.Consultorio>();

    public DbSet<Domain.Entities.Servicio> Servicios => Set<Domain.Entities.Servicio>();

    public DbSet<Domain.Entities.Doctor> Doctores => Set<Domain.Entities.Doctor>();

    public DbSet<Domain.Entities.Paciente> Pacientes => Set<Domain.Entities.Paciente>();

    public DbSet<Domain.Entities.Horario> Horarios => Set<Domain.Entities.Horario>();

    public DbSet<Domain.Entities.Ausencia> Ausencias => Set<Domain.Entities.Ausencia>();

    public DbSet<Domain.Entities.Turno> Turnos => Set<Domain.Entities.Turno>();

    public DbSet<Domain.Entities.Notificacion> Notificaciones => Set<Domain.Entities.Notificacion>();

    public DbSet<Domain.Entities.RefreshToken> RefreshTokens => Set<Domain.Entities.RefreshToken>();

    public DbSet<Domain.Entities.AuditLog> Auditoria => Set<Domain.Entities.AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ClinicaDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        AplicarMarcasDeTiempo();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        AplicarMarcasDeTiempo();
        return base.SaveChanges();
    }

    private void AplicarMarcasDeTiempo()
    {
        var ahora = DateTime.UtcNow;

        foreach (var entrada in ChangeTracker.Entries<BaseEntity>())
        {
            if (entrada.State == EntityState.Added)
            {
                entrada.Entity.CreatedAt = ahora;
                entrada.Entity.UpdatedAt = ahora;
            }
            else if (entrada.State == EntityState.Modified)
            {
                entrada.Entity.UpdatedAt = ahora;
                entrada.Property(e => e.CreatedAt).IsModified = false;
            }
        }
    }
}
