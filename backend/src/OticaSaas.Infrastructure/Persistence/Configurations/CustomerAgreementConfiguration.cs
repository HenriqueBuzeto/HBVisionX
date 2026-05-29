using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CustomerAgreementConfiguration : IEntityTypeConfiguration<CustomerAgreement>
{
    public void Configure(EntityTypeBuilder<CustomerAgreement> b)
    {
        b.ToTable("customer_agreements", t =>
        {
            t.HasCheckConstraint(
                "ck_customer_agreements_discount_type_valid",
                "discount_type IN ('percentage','fixed_value','price_table','custom')");
        });

        b.HasKey(x => x.Id).HasName("pk_customer_agreements");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.Name).HasColumnType("text").IsRequired();
        b.Property(x => x.Code).HasColumnType("text");
        b.Property(x => x.Description).HasColumnType("text");

        b.Property(x => x.DiscountType).HasColumnType("text").IsRequired();
        b.Property(x => x.DiscountValue).HasColumnType("numeric(18,2)");
        b.Property(x => x.MaxDiscountPercentage).HasColumnType("numeric(9,4)");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.HasIndex(x => x.TenantId).HasDatabaseName("ix_customer_agreements_tenant_id");

        b.HasIndex(x => new { x.TenantId, x.Active })
            .HasDatabaseName("ix_customer_agreements_tenant_active_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasIndex(x => new { x.TenantId, x.Name })
            .HasDatabaseName("ix_customer_agreements_tenant_name_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasIndex(x => new { x.TenantId, x.Code })
            .IsUnique()
            .HasDatabaseName("ux_customer_agreements_tenant_code_not_deleted")
            .HasFilter("deleted_at IS NULL AND code IS NOT NULL");

        b.HasMany(x => x.Links)
            .WithOne(x => x.Agreement)
            .HasForeignKey(x => x.AgreementId)
            .HasConstraintName("fk_customer_agreement_links_customer_agreements_agreement_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
