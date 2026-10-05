using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class ReceivablePaymentReversalConfiguration : IEntityTypeConfiguration<ReceivablePaymentReversal>
{
    public void Configure(EntityTypeBuilder<ReceivablePaymentReversal> builder)
    {
        builder.ToTable("receivable_payment_reversals");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.ReversalDate)
            .IsRequired();

        builder.Property(x => x.ReversedAmount)
            .IsRequired();

        builder.Property(x => x.Reason)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_receivable_payment_reversals_tenant_id");

        builder.HasIndex(x => x.ReceivablePaymentId)
            .HasDatabaseName("ix_receivable_payment_reversals_payment_id");

        builder.HasOne(x => x.ReceivablePayment)
            .WithMany()
            .HasForeignKey(x => x.ReceivablePaymentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
