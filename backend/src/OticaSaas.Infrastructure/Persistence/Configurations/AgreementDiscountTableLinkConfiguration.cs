using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class AgreementDiscountTableLinkConfiguration : IEntityTypeConfiguration<AgreementDiscountTableLink>
{
    public void Configure(EntityTypeBuilder<AgreementDiscountTableLink> b)
    {
        b.ToTable("agreement_discount_table_links");

        b.HasKey(x => x.Id).HasName("pk_agreement_discount_table_links");
        b.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        b.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.TenantId, x.AgreementId })
            .HasDatabaseName("ix_agreement_discount_table_links_tenant_agreement_id");

        b.HasIndex(x => new { x.TenantId, x.DiscountTableId })
            .HasDatabaseName("ix_agreement_discount_table_links_tenant_discount_table_id");

        b.HasIndex(x => new { x.TenantId, x.AgreementId, x.DiscountTableId })
            .IsUnique()
            .HasDatabaseName("ux_agreement_discount_table_links_tenant_agreement_discount_table_not_deleted")
            .HasFilter("deleted_at IS NULL");

        b.HasOne(x => x.Agreement)
            .WithMany()
            .HasForeignKey(x => x.AgreementId)
            .HasConstraintName("fk_agreement_discount_table_links_customer_agreements_agreement_id")
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.DiscountTable)
            .WithMany()
            .HasForeignKey(x => x.DiscountTableId)
            .HasConstraintName("fk_agreement_discount_table_links_discount_tables_discount_table_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
