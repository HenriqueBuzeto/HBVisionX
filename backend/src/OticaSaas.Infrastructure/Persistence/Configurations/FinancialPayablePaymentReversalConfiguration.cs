using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class FinancialPayablePaymentReversalConfiguration : IEntityTypeConfiguration<FinancialPayablePaymentReversal>
{
    public void Configure(EntityTypeBuilder<FinancialPayablePaymentReversal> builder)
    {
        builder.ToTable("FinancialPayablePaymentReversals");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.RevertedAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(r => r.Reason)
            .HasMaxLength(500)
            .IsRequired();

        builder.HasOne(r => r.FinancialPayable)
            .WithMany(fp => fp.Reversals)
            .HasForeignKey(r => r.FinancialPayableId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.FinancialPayablePayment)
            .WithMany()
            .HasForeignKey(r => r.FinancialPayablePaymentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.TenantId, r.BranchId, r.FinancialPayableId });
    }
}
