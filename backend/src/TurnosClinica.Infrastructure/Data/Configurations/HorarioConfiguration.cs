using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Infrastructure.Data.Configurations;

public class HorarioConfiguration : IEntityTypeConfiguration<Horario>
{
    public void Configure(EntityTypeBuilder<Horario> builder)
    {
        builder.ToTable("horarios");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.DiaSemana).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.HoraInicio).HasColumnType("time");
        builder.Property(x => x.HoraFin).HasColumnType("time");
        builder.Property(x => x.IntervaloMin).IsRequired();

        builder.HasIndex(x => new { x.DoctorId, x.DiaSemana });

        builder.HasOne(x => x.Doctor)
            .WithMany(x => x.Horarios)
            .HasForeignKey(x => x.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
