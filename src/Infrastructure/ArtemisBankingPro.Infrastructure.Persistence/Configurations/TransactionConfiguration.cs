using ArtemisBankingPro.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtemisBankingPro.Infrastructure.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transactions", t =>
            t.HasCheckConstraint("CK_Transactions_Amount", "[Amount] > 0"));
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Origin).HasMaxLength(50).IsRequired();
        builder.Property(t => t.Beneficiary).HasMaxLength(50).IsRequired();
        builder.Property(t => t.ResponsibleUserId).HasMaxLength(450);

        builder.HasOne(t => t.SavingsAccount)
            .WithMany(a => a.Transactions)
            .HasForeignKey(t => t.SavingsAccountId);

        builder.HasOne(t => t.CreditCard).WithMany().HasForeignKey(t => t.CreditCardId).IsRequired(false);
        builder.HasOne(t => t.Loan).WithMany().HasForeignKey(t => t.LoanId).IsRequired(false);

        // Historial por cuenta e indicadores diarios (dashboard admin y home del cajero).
        builder.HasIndex(t => new { t.SavingsAccountId, t.CreatedAt });
        builder.HasIndex(t => t.CreatedAt);
        builder.HasIndex(t => new { t.ResponsibleUserId, t.CreatedAt });
    }
}
