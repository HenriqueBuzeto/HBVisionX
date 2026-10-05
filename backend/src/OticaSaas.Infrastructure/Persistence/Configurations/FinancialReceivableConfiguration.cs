using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FinancialReceivableConfiguration : IEntityTypeConfiguration<FinancialReceivable>
{
    public void Configure(EntityTypeBuilder<FinancialReceivable> builder)
    {
        builder.ToTable("financial_receivables", t =>
        {
            t.HasCheckConstraint("ck_financial_receivables_status", "\"status\" IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED', 'renegotiated', 'RENEGOTIATED')");
            t.HasCheckConstraint("ck_financial_receivables_source", "\"source\" IN ('migration', 'manual', 'sale')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Ignore(x => x.OriginalAmount);
        builder.Ignore(x => x.SalePaymentId);
        builder.Ignore(x => x.PaymentMethod);
        builder.Ignore(x => x.Payments);
        builder.Ignore(x => x.Reversals);

        builder.Property(x => x.Description)
            .IsRequired();

        builder.Property(x => x.Amount)
            .IsRequired();

        builder.Property(x => x.IssueDate)
            .IsRequired();

        builder.Property(x => x.DueDate)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue("open");

        builder.Property(x => x.Source)
            .IsRequired()
            .HasDefaultValue("manual");

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.Version)
            .IsConcurrencyToken()
            .HasDefaultValue(1);

        builder.Ignore(x => x.ReceivableNumber);

        builder.Property(x => x.InstallmentNumber);
        builder.Property(x => x.TotalInstallments);

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_financial_receivables_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId })
            .HasDatabaseName("ix_financial_receivables_tenant_branch_id");

        builder.HasIndex(x => new { x.TenantId, x.CustomerId })
            .HasDatabaseName("ix_financial_receivables_tenant_customer_id");

        builder.HasIndex(x => new { x.TenantId, x.SaleId })
            .HasDatabaseName("ix_financial_receivables_tenant_sale_id");

        builder.HasIndex(x => new { x.TenantId, x.OriginType, x.OriginId })
            .HasDatabaseName("ix_financial_receivables_tenant_origin_id");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.Sale)
            .WithMany()
            .HasForeignKey(x => x.SaleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
