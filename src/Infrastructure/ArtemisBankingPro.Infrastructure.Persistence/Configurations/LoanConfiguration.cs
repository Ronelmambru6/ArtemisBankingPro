using ArtemisBankingPro.Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtemisBankingPro.Infrastructure.Persistence.Configurations;

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans", t =>
        {
            t.HasCheckConstraint("CK_Loans_Amount", "[Amount] > 0");
            t.HasCheckConstraint("CK_Loans_TermInMonths", "[TermInMonths] BETWEEN 6 AND 60 AND [TermInMonths] % 6 = 0");
            t.HasCheckConstraint("CK_Loans_AnnualInterestRate", "[AnnualInterestRate] >= 0");
        });
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Number).HasMaxLength(9).IsFixedLength().IsRequired();
        builder.HasIndex(l => l.Number).IsUnique();

        builder.Property(l => l.UserId).HasMaxLength(450).IsRequired();
        builder.HasIndex(l => l.UserId);

        builder.Property(l => l.AnnualInterestRate).HasPrecision(5, 2);
        builder.Property(l => l.AssignedByUserId).HasMaxLength(450).IsRequired();

        builder.HasMany(l => l.Installments)
            .WithOne(i => i.Loan)
            .HasForeignKey(i => i.LoanId);
    }
}
