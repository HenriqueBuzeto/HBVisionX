using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class SubscriptionPaymentConfiguration : IEntityTypeConfiguration<SubscriptionPayment>
{
    public void Configure(EntityTypeBuilder<SubscriptionPayment> builder)
    {
        builder.ToTable("subscription_payments", t =>
        {
            t.HasCheckConstraint("ck_subscription_payments_status", "\"status\" IN ('paid','refunded','chargeback')");
            t.HasCheckConstraint("ck_subscription_payments_method", "\"method\" IN ('pix','boleto','card','transfer','cash','other')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("paid")
            .HasMaxLength(30);

        builder.Property(x => x.Method)
            .IsRequired()
            .HasDefaultValue("pix")
            .HasMaxLength(30);

        builder.Property(x => x.Amount)
            .HasPrecision(12, 2);

        builder.Property(x => x.Provider)
            .IsRequired()
            .HasDefaultValue("none")
            .HasMaxLength(30);

        builder.Property(x => x.ProviderPaymentId)
            .HasMaxLength(120);

        builder.Property(x => x.ProviderPayload)
            .HasColumnType("jsonb");

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_subscription_payments_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.InvoiceId, x.PaidAt })
            .HasDatabaseName("ix_subscription_payments_tenant_invoice_paid_at");

        builder.HasIndex(x => new { x.TenantId, x.Provider, x.ProviderPaymentId })
            .HasDatabaseName("ux_subscription_payments_tenant_provider_payment_id")
            .IsUnique()
            .HasFilter("\"provider_payment_id\" IS NOT NULL");

        builder.HasOne(x => x.Invoice)
            .WithMany()
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
