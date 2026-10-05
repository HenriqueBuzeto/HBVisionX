using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class ProductCategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
{
    public void Configure(EntityTypeBuilder<ProductCategory> builder)
    {
        builder.ToTable("product_categories");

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

        builder.Property(x => x.NodeType)
            .IsRequired()
            .HasDefaultValue("CATEGORY");

        builder.Property(x => x.SortOrder)
            .HasDefaultValue(0);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.Version)
            .IsConcurrencyToken()
            .HasDefaultValue(1);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasOne(x => x.Parent)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        // Chave composta para Composite Tenant FK
        builder.HasIndex(x => new { x.TenantId, x.Id })
            .HasDatabaseName("ux_product_categories_tenant_id")
            .IsUnique();

        // Índice único raiz (ParentId NULL)
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName })
            .HasDatabaseName("ux_product_categories_root_normalized_name")
            .IsUnique()
            .HasFilter("\"parent_id\" IS NULL AND \"deleted_at\" IS NULL");

        // Índice único filho (ParentId NOT NULL)
        builder.HasIndex(x => new { x.TenantId, x.ParentId, x.NormalizedName })
            .HasDatabaseName("ux_product_categories_child_normalized_name")
            .IsUnique()
            .HasFilter("\"parent_id\" IS NOT NULL AND \"deleted_at\" IS NULL");
    }
}
