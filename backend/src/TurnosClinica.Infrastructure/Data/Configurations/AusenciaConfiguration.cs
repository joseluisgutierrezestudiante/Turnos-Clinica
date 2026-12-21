using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Infrastructure.Data.Configurations;

public class AusenciaConfiguration : IEntityTypeConfiguration<Ausencia>
{
    public void Configure(EntityTypeBuilder<Ausencia> builder)
    {
        builder.ToTable("ausencias");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Desde).HasColumnType("datetime(6)");
        builder.Property(x => x.Hasta).HasColumnType("datetime(6)");
        builder.Property(x => x.Tipo).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Motivo).HasMaxLength(500);

        builder.HasIndex(x => new { x.DoctorId, x.Desde });
        builder.HasIndex(x => x.Estado);

        builder.HasOne(x => x.Doctor)
            .WithMany(x => x.Ausencias)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.AprobadaPor)
            .WithMany()
            .HasForeignKey(x => x.AprobadaPorId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
