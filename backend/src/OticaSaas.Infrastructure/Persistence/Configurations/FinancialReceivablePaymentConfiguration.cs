using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FinancialReceivablePaymentConfiguration : IEntityTypeConfiguration<FinancialReceivablePayment>
{
    public void Configure(EntityTypeBuilder<FinancialReceivablePayment> builder)
    {
        builder.ToTable("financial_receivable_payments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.DiscountAmount)
            .HasPrecision(18, 2)
            .HasDefaultValue(0);

        builder.Property(x => x.InterestAmount)
            .HasPrecision(18, 2)
            .HasDefaultValue(0);

        builder.Property(x => x.PenaltyAmount)
            .HasPrecision(18, 2)
            .HasDefaultValue(0);

        builder.Property(x => x.PaidAt)
            .IsRequired();

        builder.Property(x => x.PaymentMethod)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.UserId)
            .IsRequired();

        builder.Property(x => x.IdempotencyKey)
            .HasMaxLength(100);

        builder.Property(x => x.Notes)
            .HasMaxLength(500);

        builder.Property(x => x.ExternalReference)
            .HasMaxLength(100);

        builder.HasIndex(x => new { x.TenantId, x.BranchId, x.FinancialReceivableId })
            .HasDatabaseName("ix_financial_receivable_payments_tenant_branch_receivable");

        builder.HasIndex(x => new { x.TenantId, x.IdempotencyKey })
            .IsUnique()
            .HasDatabaseName("ux_financial_receivable_payments_tenant_idempotency");

        builder.HasOne(x => x.FinancialReceivable)
            .WithMany(x => x.Payments)
            .HasForeignKey(x => x.FinancialReceivableId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
