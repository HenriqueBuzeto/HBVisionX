using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public sealed class ProductFiscalProfileConfiguration : IEntityTypeConfiguration<ProductFiscalProfile>
{
    public void Configure(EntityTypeBuilder<ProductFiscalProfile> builder)
    {
        builder.ToTable("product_fiscal_profiles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Ncm).HasMaxLength(16);
        builder.Property(x => x.Cest).HasMaxLength(16);
        builder.Property(x => x.TaxUnit).HasMaxLength(10).HasDefaultValue("UN");
        builder.Property(x => x.CfopSaidaInterna).HasMaxLength(16);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.ProductId })
            .IsUnique()
            .HasDatabaseName("ux_product_fiscal_profiles_tenant_product_id")
            .HasFilter("\"deleted_at\" IS NULL");

        builder.HasIndex(x => new { x.TenantId, x.CreatedAt })
            .HasDatabaseName("ix_product_fiscal_profiles_tenant_created_at_desc");

        builder.HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
