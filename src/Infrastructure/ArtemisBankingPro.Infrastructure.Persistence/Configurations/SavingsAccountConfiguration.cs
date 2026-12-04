using ArtemisBankingPro.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtemisBankingPro.Infrastructure.Persistence.Configurations;

public class SavingsAccountConfiguration : IEntityTypeConfiguration<SavingsAccount>
{
    public void Configure(EntityTypeBuilder<SavingsAccount> builder)
    {
        builder.ToTable("SavingsAccounts");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Number).HasMaxLength(9).IsFixedLength().IsRequired();
        builder.HasIndex(a => a.Number).IsUnique();

        builder.Property(a => a.UserId).HasMaxLength(450).IsRequired();
        builder.HasIndex(a => a.UserId);

        builder.Property(a => a.AssignedByUserId).HasMaxLength(450);
    }
}
