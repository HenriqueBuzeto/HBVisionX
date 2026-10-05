using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FinancialPayableConfiguration : IEntityTypeConfiguration<FinancialPayable>
{
    public void Configure(EntityTypeBuilder<FinancialPayable> builder)
    {
        builder.ToTable("financial_payables", t =>
        {
            t.HasCheckConstraint("ck_financial_payables_status", "\"status\" IN ('open', 'OPEN', 'partially_paid', 'PARTIALLY_PAID', 'paid', 'PAID', 'overdue', 'OVERDUE', 'canceled', 'CANCELED')");
            t.HasCheckConstraint("ck_financial_payables_source", "\"source\" IN ('migration', 'manual', 'sale', 'PURCHASE_RECONCILIATION')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Ignore(x => x.PurchaseId);
        builder.Ignore(x => x.PurchaseReconciliationId);
        builder.Ignore(x => x.DocumentType);
        builder.Ignore(x => x.DocumentNumber);
        builder.Ignore(x => x.FiscalKey);
        builder.Ignore(x => x.PayableNumber);
        builder.Ignore(x => x.OriginType);
        builder.Ignore(x => x.OriginId);
        builder.Ignore(x => x.PaymentMethod);
        builder.Ignore(x => x.InstallmentNumber);
        builder.Ignore(x => x.TotalInstallments);
        builder.Ignore(x => x.Version);
        builder.Ignore(x => x.OriginalAmount);
        builder.Ignore(x => x.PaidAmount);
        builder.Ignore(x => x.PaidDate);
        builder.Ignore(x => x.RemainingAmount);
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

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_financial_payables_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.BranchId })
            .HasDatabaseName("ix_financial_payables_tenant_branch_id");

        builder.HasIndex(x => new { x.TenantId, x.SupplierId })
            .HasDatabaseName("ix_financial_payables_tenant_supplier_id");

        builder.HasIndex(x => new { x.TenantId, x.FinancialAccountId })
            .HasDatabaseName("ix_financial_payables_tenant_financial_account_id");

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.FinancialAccount)
            .WithMany(x => x.Payables)
            .HasForeignKey(x => new { x.TenantId, x.FinancialAccountId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
