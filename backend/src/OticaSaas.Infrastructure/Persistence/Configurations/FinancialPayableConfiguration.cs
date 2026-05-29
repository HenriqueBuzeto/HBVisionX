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
            t.HasCheckConstraint("ck_financial_payables_status", "\"status\" IN ('open', 'paid', 'overdue', 'canceled')");
            t.HasCheckConstraint("ck_financial_payables_source", "\"source\" IN ('migration', 'manual', 'sale')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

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

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
