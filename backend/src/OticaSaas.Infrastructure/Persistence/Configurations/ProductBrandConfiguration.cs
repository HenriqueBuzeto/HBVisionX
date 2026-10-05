using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class ProductBrandConfiguration : IEntityTypeConfiguration<ProductBrand>
{
    public void Configure(EntityTypeBuilder<ProductBrand> builder)
    {
        builder.ToTable("product_brands");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name)
            .IsRequired();

        builder.Property(x => x.Code)
            .HasMaxLength(50);

        builder.Property(x => x.NormalizedName)
            .IsRequired()
            .HasDefaultValue(string.Empty);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.Version)
            .IsConcurrencyToken()
            .HasDefaultValue(1);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        // Chave composta para Composite Tenant FK
        builder.HasIndex(x => new { x.TenantId, x.Id })
            .HasDatabaseName("ux_product_brands_tenant_id")
            .IsUnique();

        // Índice único por NormalizedName respeitando soft delete
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName })
            .HasDatabaseName("ux_product_brands_tenant_normalized_name")
            .IsUnique()
            .HasFilter("\"deleted_at\" IS NULL");
    }
}
