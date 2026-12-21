using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Infrastructure.Data.Configurations;

public class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("doctores");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Matricula).HasMaxLength(60);

        builder.HasIndex(x => x.UserId).IsUnique();
        builder.HasIndex(x => x.EspecialidadId);

        builder.HasOne(x => x.User)
            .WithOne(x => x.Doctor)
            .HasForeignKey<Doctor>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Especialidad)
            .WithMany(x => x.Doctores)
            .HasForeignKey(x => x.EspecialidadId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(x => x.Horarios)
            .WithOne(x => x.Doctor)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Ausencias)
            .WithOne(x => x.Doctor)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
