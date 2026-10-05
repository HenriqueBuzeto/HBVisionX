using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class FinancialAccountConfiguration : IEntityTypeConfiguration<FinancialAccount>
{
    public void Configure(EntityTypeBuilder<FinancialAccount> builder)
    {
        builder.ToTable("financial_accounts", t =>
        {
            t.HasCheckConstraint("ck_financial_accounts_nature", 
                "\"nature\" IN ('OPERATING_EXPENSE', 'FINANCIAL_EXPENSE', 'FINANCIAL_REVENUE', 'INVENTORY_ACQUISITION', 'CAPEX', 'TAX', 'OTHER')");
            t.HasCheckConstraint("ck_financial_accounts_dre_behavior", 
                "\"dre_behavior\" IN ('REVENUE_DEDUCTION', 'OPERATING_EXPENSE', 'FINANCIAL_RESULT', 'NON_DRE')");
            t.HasCheckConstraint("ck_financial_accounts_level_positive", "\"level\" > 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Code)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.NormalizedCode)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.Level)
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(x => x.Nature)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.DreBehavior)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.SortOrder)
            .HasDefaultValue(0)
            .IsRequired();

        // OCC com Version inteiro incremental
        builder.Property(x => x.Version)
            .IsConcurrencyToken()
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");

        builder.Property(x => x.UpdatedAt)
            .HasDefaultValueSql("now()");

        // Chave composta para Tenant Isolation
        builder.HasIndex(x => new { x.TenantId, x.Id })
            .IsUnique()
            .HasDatabaseName("ux_financial_accounts_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasFilter("deleted_at IS NULL")
            .HasDatabaseName("ux_financial_accounts_tenant_code");

        builder.HasIndex(x => new { x.TenantId, x.ParentId })
            .HasDatabaseName("ix_financial_accounts_tenant_parent_id");

        // Auto-relacionamento hierárquico com Composite Tenant FK
        builder.HasOne(x => x.Parent)
            .WithMany(x => x.Children)
            .HasForeignKey(x => new { x.TenantId, x.ParentId })
            .HasPrincipalKey(x => new { x.TenantId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
