using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class ReceivablePaymentAllocationConfiguration : IEntityTypeConfiguration<ReceivablePaymentAllocation>
{
    public void Configure(EntityTypeBuilder<ReceivablePaymentAllocation> builder)
    {
        builder.ToTable("receivable_payment_allocations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.AllocatedAmount)
            .IsRequired();

        builder.Property(x => x.PreviousRemainingAmount)
            .IsRequired();

        builder.Property(x => x.NewRemainingAmount)
            .IsRequired();

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_receivable_payment_allocations_tenant_id");

        builder.HasIndex(x => x.ReceivablePaymentId)
            .HasDatabaseName("ix_receivable_payment_allocations_payment_id");

        builder.HasIndex(x => x.FinancialReceivableId)
            .HasDatabaseName("ix_receivable_payment_allocations_receivable_id");

        builder.HasOne(x => x.ReceivablePayment)
            .WithMany(p => p.Allocations)
            .HasForeignKey(x => x.ReceivablePaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.FinancialReceivable)
            .WithMany()
            .HasForeignKey(x => x.FinancialReceivableId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
