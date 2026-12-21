using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnosClinica.Domain.Entities;

namespace TurnosClinica.Infrastructure.Data.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ReemplazadoPorHash).HasMaxLength(64);
        builder.Property(x => x.CreadoIp).HasMaxLength(60);
        builder.Property(x => x.ExpiraEn).HasColumnType("datetime(6)");
        builder.Property(x => x.RevocadoEn).HasColumnType("datetime(6)");

        builder.HasIndex(x => x.TokenHash).IsUnique();

        builder.Ignore(x => x.EstaVigente);

        builder.HasOne(x => x.User)
            .WithMany(x => x.RefreshTokens)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
