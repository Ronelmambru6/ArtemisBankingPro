using ArtemisBankingPro.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtemisBankingPro.Infrastructure.Persistence.Configurations;

public class CardConsumptionConfiguration : IEntityTypeConfiguration<CardConsumption>
{
    public void Configure(EntityTypeBuilder<CardConsumption> builder)
    {
        builder.ToTable("CardConsumptions", t =>
            t.HasCheckConstraint("CK_CardConsumptions_Amount", "[Amount] > 0"));
        builder.HasKey(c => c.Id);

        builder.HasOne(c => c.Commerce)
            .WithMany(m => m.Consumptions)
            .HasForeignKey(c => c.CommerceId)
            .IsRequired(false);

        builder.HasIndex(c => new { c.CreditCardId, c.CreatedAt });
    }
}
