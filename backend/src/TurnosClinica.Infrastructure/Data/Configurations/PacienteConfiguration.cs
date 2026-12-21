using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Infrastructure.Data.Configurations;

public class PacienteConfiguration : IEntityTypeConfiguration<Paciente>
{
    public void Configure(EntityTypeBuilder<Paciente> builder)
    {
        builder.ToTable("pacientes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.NumeroHistoria).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Nombre).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Apellidos).HasMaxLength(150);
        builder.Property(x => x.Telefono).HasMaxLength(40);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.ObraSocial).HasMaxLength(120);
        builder.Property(x => x.Alergias).HasMaxLength(1000);
        builder.Property(x => x.Notas).HasMaxLength(2000);
        builder.Property(x => x.Genero).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.FechaNacimiento).HasColumnType("date");

        builder.HasIndex(x => x.NumeroHistoria).IsUnique();
        builder.HasIndex(x => x.Email);
        builder.HasIndex(x => x.Apellidos);

        builder.HasOne(x => x.User)
            .WithOne(x => x.Paciente)
            .HasForeignKey<Paciente>(x => x.UserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
