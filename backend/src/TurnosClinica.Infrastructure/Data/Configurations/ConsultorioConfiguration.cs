using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Infrastructure.Data.Configurations;

public class ConsultorioConfiguration : IEntityTypeConfiguration<Consultorio>
{
    public void Configure(EntityTypeBuilder<Consultorio> builder)
    {
        builder.ToTable("consultorios");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Nombre).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Piso).HasMaxLength(40);

        builder.HasIndex(x => x.Nombre).IsUnique();
    }
}
