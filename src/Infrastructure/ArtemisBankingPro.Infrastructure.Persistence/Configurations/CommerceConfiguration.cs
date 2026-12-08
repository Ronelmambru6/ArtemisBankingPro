using ArtemisBankingPro.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtemisBankingPro.Infrastructure.Persistence.Configurations;

public class CommerceConfiguration : IEntityTypeConfiguration<Commerce>
{
    public void Configure(EntityTypeBuilder<Commerce> builder)
    {
        builder.ToTable("Commerces");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name).HasMaxLength(150).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(500);
        builder.Property(c => c.Email).HasMaxLength(256).IsRequired();
        builder.Property(c => c.PhoneNumber).HasMaxLength(20);
        builder.Property(c => c.Rnc).HasMaxLength(20).IsRequired();
        builder.Property(c => c.UserId).HasMaxLength(450);
        builder.Property(c => c.CreatedByUserId).HasMaxLength(450).IsRequired();

        builder.HasIndex(c => c.Rnc).IsUnique();
        builder.HasIndex(c => c.Email).IsUnique();

        // Un comercio solo puede tener un usuario asociado (y un usuario un solo comercio).
        builder.HasIndex(c => c.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
    }
}
