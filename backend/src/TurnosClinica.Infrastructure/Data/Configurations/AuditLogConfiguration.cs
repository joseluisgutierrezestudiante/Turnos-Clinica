using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Infrastructure.Data.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("auditoria");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Accion).HasMaxLength(60).IsRequired();
        builder.Property(x => x.Entidad).HasMaxLength(80).IsRequired();
        builder.Property(x => x.EntidadId).HasMaxLength(60);
        builder.Property(x => x.Detalle).HasMaxLength(2000);

        builder.HasIndex(x => x.CreatedAt);
        builder.HasIndex(x => x.Entidad);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
