using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class SubscriptionInvoiceConfiguration : IEntityTypeConfiguration<SubscriptionInvoice>
{
    public void Configure(EntityTypeBuilder<SubscriptionInvoice> builder)
    {
        builder.ToTable("subscription_invoices", t =>
        {
            t.HasCheckConstraint("ck_subscription_invoices_status", "\"status\" IN ('open','paid','overdue','canceled')");
            t.HasCheckConstraint("ck_subscription_invoices_competence", "\"competence\" ~ '^\\\\d{4}-\\\\d{2}$'");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("open")
            .HasMaxLength(30);

        builder.Property(x => x.Competence)
            .IsRequired()
            .HasMaxLength(7);

        builder.Property(x => x.Amount)
            .HasPrecision(12, 2);

        builder.Property(x => x.Currency)
            .IsRequired()
            .HasDefaultValue("BRL")
            .HasMaxLength(10);

        builder.Property(x => x.Provider)
            .IsRequired()
            .HasDefaultValue("none")
            .HasMaxLength(30);

        builder.Property(x => x.ProviderInvoiceId)
            .HasMaxLength(120);

        builder.Property(x => x.ProviderStatus)
            .HasMaxLength(60);

        builder.Property(x => x.PaymentLinkUrl)
            .HasMaxLength(500);

        builder.Property(x => x.BoletoUrl)
            .HasMaxLength(500);

        builder.Property(x => x.PixCopyPaste)
            .HasMaxLength(2000);

        builder.Property(x => x.ProviderPayload)
            .HasColumnType("jsonb");

        builder.Property(x => x.OverdueAt);

        builder.Property(x => x.InvoiceNumber).HasMaxLength(100);
        builder.Property(x => x.BillingCycle).HasMaxLength(50);
        builder.Property(x => x.CancelledAt);
        builder.Property(x => x.LastNotificationSentAt);
        builder.Property(x => x.PixQrCode).HasMaxLength(2000);

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_subscription_invoices_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.Status, x.DueDate })
            .HasDatabaseName("ix_subscription_invoices_tenant_status_due_date");

        builder.HasIndex(x => new { x.TenantId, x.SubscriptionId, x.DueDate })
            .HasDatabaseName("ix_subscription_invoices_tenant_subscription_due_date");

        builder.HasIndex(x => new { x.TenantId, x.SubscriptionId, x.Competence })
            .HasDatabaseName("ux_subscription_invoices_tenant_subscription_competence")
            .IsUnique()
            .HasFilter("\"deleted_at\" IS NULL");

        builder.HasOne(x => x.Subscription)
            .WithMany()
            .HasForeignKey(x => x.SubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(x => x.BaseAmount).HasPrecision(12, 2).HasDefaultValue(0.00m);
        builder.Property(x => x.DiscountPercentage).HasPrecision(5, 2).HasDefaultValue(0.00m);
        builder.Property(x => x.DiscountAmount).HasPrecision(12, 2).HasDefaultValue(0.00m);
        builder.Property(x => x.FinalAmount).HasPrecision(12, 2).HasDefaultValue(0.00m);
        builder.Property(x => x.SettlementClassification).HasMaxLength(30).HasDefaultValue("standard_payment");
        builder.Property(x => x.PlanCodeSnapshot).HasMaxLength(50);
        builder.Property(x => x.LegalEntityCnpjSnapshot).HasMaxLength(14);
        builder.Property(x => x.LegalEntityRazaoSocialSnapshot).HasMaxLength(200);
        builder.Property(x => x.BranchNameSnapshot).HasMaxLength(150);
        builder.Property(x => x.AppliedCouponCode).HasMaxLength(50);

        builder.HasOne(x => x.BranchSubscription)
            .WithMany()
            .HasForeignKey(x => x.BranchSubscriptionId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.LegalEntity)
            .WithMany()
            .HasForeignKey(x => x.LegalEntityId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
