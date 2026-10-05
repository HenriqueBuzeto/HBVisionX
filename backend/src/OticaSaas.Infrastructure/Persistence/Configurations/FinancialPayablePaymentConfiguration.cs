using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class FinancialPayablePaymentConfiguration : IEntityTypeConfiguration<FinancialPayablePayment>
{
    public void Configure(EntityTypeBuilder<FinancialPayablePayment> builder)
    {
        builder.ToTable("FinancialPayablePayments");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(p => p.DiscountAmount)
            .HasPrecision(18, 2)
            .HasDefaultValue(0m);

        builder.Property(p => p.InterestAmount)
            .HasPrecision(18, 2)
            .HasDefaultValue(0m);

        builder.Property(p => p.PenaltyAmount)
            .HasPrecision(18, 2)
            .HasDefaultValue(0m);

        builder.Property(p => p.PaymentMethod)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(p => p.IdempotencyKey)
            .HasMaxLength(100);

        builder.Property(p => p.Notes)
            .HasMaxLength(500);

        builder.HasOne(p => p.FinancialPayable)
            .WithMany(fp => fp.Payments)
            .HasForeignKey(p => p.FinancialPayableId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.TenantId, p.BranchId, p.FinancialPayableId });
    }
}
