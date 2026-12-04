using ArtemisBankingPro.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtemisBankingPro.Infrastructure.Persistence.Configurations;

public class CreditCardConfiguration : IEntityTypeConfiguration<CreditCard>
{
    public void Configure(EntityTypeBuilder<CreditCard> builder)
    {
        builder.ToTable("CreditCards", t =>
        {
            t.HasCheckConstraint("CK_CreditCards_CreditLimit", "[CreditLimit] > 0");
            t.HasCheckConstraint("CK_CreditCards_Debt", "[Debt] >= 0");
        });
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Number).HasMaxLength(16).IsFixedLength().IsRequired();
        builder.HasIndex(c => c.Number).IsUnique();

        builder.Property(c => c.CvcHash).HasMaxLength(64).IsRequired();

        builder.Property(c => c.UserId).HasMaxLength(450).IsRequired();
        builder.HasIndex(c => c.UserId);

        builder.Property(c => c.AssignedByUserId).HasMaxLength(450).IsRequired();

        builder.HasMany(c => c.Consumptions)
            .WithOne(x => x.CreditCard)
            .HasForeignKey(x => x.CreditCardId);
    }
}
