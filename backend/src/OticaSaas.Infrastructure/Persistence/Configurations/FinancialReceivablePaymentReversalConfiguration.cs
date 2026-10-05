using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FinancialReceivablePaymentReversalConfiguration : IEntityTypeConfiguration<FinancialReceivablePaymentReversal>
{
    public void Configure(EntityTypeBuilder<FinancialReceivablePaymentReversal> builder)
    {
        builder.ToTable("financial_receivable_payment_reversals");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.RevertedAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.RevertedAt)
            .IsRequired();

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.Reason)
            .IsRequired()
            .HasMaxLength(255);

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.FinancialReceivableId })
            .HasDatabaseName("ix_financial_receivable_payment_reversals_tenant_branch_receivable");

        builder.HasOne(x => x.FinancialReceivable)
            .WithMany(x => x.Reversals)
            .HasForeignKey(x => x.FinancialReceivableId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Payment)
            .WithMany()
            .HasForeignKey(x => x.FinancialReceivablePaymentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
