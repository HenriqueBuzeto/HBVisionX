using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CustomerCreditLimitConfiguration : IEntityTypeConfiguration<CustomerCreditLimit>
{
    public void Configure(EntityTypeBuilder<CustomerCreditLimit> b)
    {
        b.ToTable("customer_credit_limits", t =>
        {
            t.HasCheckConstraint(
                "ck_customer_credit_limits_risk_level_valid",
                "risk_level IN ('low','medium','high','blocked')");
        });

        b.HasKey(x => x.Id).HasName("pk_customer_credit_limits");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreditLimit).HasColumnType("numeric(18,2)");
        b.Property(x => x.RiskLevel).HasColumnType("text").IsRequired();

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.HasIndex(x => x.TenantId).HasDatabaseName("ix_customer_credit_limits_tenant_id");

        b.HasIndex(x => new { x.TenantId, x.CustomerId })
            .IsUnique()
            .HasDatabaseName("ux_customer_credit_limits_tenant_customer_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasIndex(x => new { x.TenantId, x.CustomerId, x.Active })
            .HasDatabaseName("ix_customer_credit_limits_tenant_customer_active_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .HasConstraintName("fk_customer_credit_limits_customers_customer_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
