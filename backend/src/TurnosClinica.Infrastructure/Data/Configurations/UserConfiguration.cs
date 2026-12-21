using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("usuarios");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Telefono).HasMaxLength(40);
        builder.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Rol).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.UltimoAcceso).HasColumnType("datetime(6)");

        builder.HasIndex(x => x.Email).IsUnique();
        builder.HasIndex(x => x.Rol);

        builder.HasOne(x => x.Doctor)
            .WithOne(x => x.User)
            .HasForeignKey<Doctor>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Paciente)
            .WithOne(x => x.User)
            .HasForeignKey<Paciente>(x => x.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
