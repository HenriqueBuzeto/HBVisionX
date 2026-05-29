using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class CustomerAgreementLinkConfiguration : IEntityTypeConfiguration<CustomerAgreementLink>
{
    public void Configure(EntityTypeBuilder<CustomerAgreementLink> b)
    {
        b.ToTable("customer_agreement_links");

        b.HasKey(x => x.Id).HasName("pk_customer_agreement_links");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CardNumber).HasColumnType("text");

        b.Property(x => x.IsPrimary).HasColumnName("is_primary");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.HasIndex(x => x.TenantId).HasDatabaseName("ix_customer_agreement_links_tenant_id");

        b.HasIndex(x => new { x.TenantId, x.CustomerId, x.AgreementId })
            .IsUnique()
            .HasDatabaseName("ux_customer_agreement_links_tenant_customer_agreement_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasIndex(x => new { x.TenantId, x.CustomerId, x.Active })
            .HasDatabaseName("ix_customer_agreement_links_tenant_customer_active_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasIndex(x => new { x.TenantId, x.CustomerId })
            .IsUnique()
            .HasDatabaseName("ux_customer_agreement_links_tenant_customer_primary_active_not_deleted")
            .HasFilter("deleted_at IS NULL AND active AND is_primary");

        b.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .HasConstraintName("fk_customer_agreement_links_customers_customer_id")
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Agreement)
            .WithMany(x => x.Links)
            .HasForeignKey(x => x.AgreementId)
            .HasConstraintName("fk_customer_agreement_links_customer_agreements_agreement_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
