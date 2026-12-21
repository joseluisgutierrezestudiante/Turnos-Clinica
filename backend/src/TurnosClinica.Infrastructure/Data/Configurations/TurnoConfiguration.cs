using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Infrastructure.Data.Configurations;

public class TurnoConfiguration : IEntityTypeConfiguration<Turno>
{
    public void Configure(EntityTypeBuilder<Turno> builder)
    {
        builder.ToTable("turnos");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
        builder.Property(x => x.FechaInicio).HasColumnType("datetime(6)");
        builder.Property(x => x.FechaFin).HasColumnType("datetime(6)");
        builder.Property(x => x.Estado).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.MotivoConsulta).HasMaxLength(500);
        builder.Property(x => x.Notas).HasMaxLength(2000);
        builder.Property(x => x.MotivoCancelacion).HasMaxLength(500);
        builder.Property(x => x.ConfirmadaEn).HasColumnType("datetime(6)");
        builder.Property(x => x.FinalizadaEn).HasColumnType("datetime(6)");

        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.HasIndex(x => new { x.DoctorId, x.FechaInicio });
        builder.HasIndex(x => new { x.PacienteId, x.FechaInicio });
        builder.HasIndex(x => new { x.ConsultorioId, x.FechaInicio });
        builder.HasIndex(x => x.Estado);
        builder.HasIndex(x => x.FechaFin);

        builder.Ignore(x => x.EstaActiva);

        builder.HasOne(x => x.Paciente)
            .WithMany(x => x.Turnos)
            .HasForeignKey(x => x.PacienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Doctor)
            .WithMany(x => x.Turnos)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Servicio)
            .WithMany(x => x.Turnos)
            .HasForeignKey(x => x.ServicioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Consultorio)
            .WithMany(x => x.Turnos)
            .HasForeignKey(x => x.ConsultorioId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.CreadoPor)
            .WithMany()
            .HasForeignKey(x => x.CreadoPorId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.CanceladoPor)
            .WithMany()
            .HasForeignKey(x => x.CanceladoPorId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
