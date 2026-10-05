using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.Status).IsRequired().HasDefaultValue("active");
        builder.Property(x => x.Price).HasPrecision(12, 2);
        builder.Property(x => x.Cost).HasPrecision(12, 2);
        builder.Property(x => x.ProductType).IsRequired().HasDefaultValue("frame");
        builder.Property(x => x.StockControl).HasDefaultValue(true);

        builder.Property(x => x.Version)
            .IsConcurrencyToken()
            .HasDefaultValue(1);

        builder.Property(x => x.TaxProfile).HasColumnType("jsonb");
        builder.Property(x => x.Attributes).HasColumnType("jsonb");

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_products_tenant_id");

        builder.HasIndex(x => new { x.TenantId, x.CreatedAt })
            .HasDatabaseName("ix_products_tenant_created_at_desc");

        // Partial unique index for SKU
        builder.HasIndex(x => new { x.TenantId, x.Sku })
            .IsUnique()
            .HasDatabaseName("ux_products_tenant_sku")
            .HasFilter("\"sku\" IS NOT NULL AND \"deleted_at\" IS NULL");

        builder.HasIndex(x => new { x.TenantId, x.Id })
            .HasDatabaseName("ux_products_tenant_id")
            .IsUnique();

        builder.HasOne(x => x.Brand)
            .WithMany()
            .HasForeignKey(x => x.BrandId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Model)
            .WithMany()
            .HasForeignKey(x => x.ModelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Collection)
            .WithMany()
            .HasForeignKey(x => x.CollectionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
