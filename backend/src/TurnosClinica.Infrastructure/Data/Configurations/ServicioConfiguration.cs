using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Infrastructure.Data.Configurations;

public class ServicioConfiguration : IEntityTypeConfiguration<Servicio>
{
    public void Configure(EntityTypeBuilder<Servicio> builder)
    {
        builder.ToTable("servicios");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Descripcion).HasMaxLength(500);
        builder.Property(x => x.DuracionMin).IsRequired();
        builder.Property(x => x.Precio).HasPrecision(10, 2).IsRequired();

        builder.HasIndex(x => x.Nombre).IsUnique();

        builder.HasOne(x => x.Especialidad)
            .WithMany(x => x.Servicios)
            .HasForeignKey(x => x.EspecialidadId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
