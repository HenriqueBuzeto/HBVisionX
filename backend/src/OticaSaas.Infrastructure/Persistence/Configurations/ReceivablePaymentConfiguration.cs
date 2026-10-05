using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class ReceivablePaymentConfiguration : IEntityTypeConfiguration<ReceivablePayment>
{
    public void Configure(EntityTypeBuilder<ReceivablePayment> builder)
    {
        builder.ToTable("receivable_payments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.AmountPaid)
            .IsRequired();

        builder.Property(x => x.PaymentMethod)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.PaymentDate)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_receivable_payments_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId })
            .HasDatabaseName("ix_receivable_payments_tenant_branch_id");

        builder.HasIndex(x => new { x.TenantId, x.CustomerId })
            .HasDatabaseName("ix_receivable_payments_tenant_customer_id");

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CashSession)
            .WithMany()
            .HasForeignKey(x => x.CashSessionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
