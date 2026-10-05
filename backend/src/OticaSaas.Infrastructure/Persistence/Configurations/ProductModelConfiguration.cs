using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class ProductModelConfiguration : IEntityTypeConfiguration<ProductModel>
{
    public void Configure(EntityTypeBuilder<ProductModel> builder)
    {
        builder.ToTable("product_models");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.Code).IsRequired();
        builder.Property(x => x.NormalizedCode).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);

        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        // Chave composta para Composite Tenant FK
        builder.HasIndex(x => new { x.TenantId, x.Id })
            .HasDatabaseName("ux_product_models_tenant_id")
            .IsUnique();

        // Unique por Tenant + Brand + NormalizedCode respeitando soft delete
        builder.HasIndex(x => new { x.TenantId, x.BrandId, x.NormalizedCode })
            .HasDatabaseName("ux_product_models_tenant_brand_code")
            .IsUnique()
            .HasFilter("\"deleted_at\" IS NULL");

        builder.HasOne(x => x.Brand)
            .WithMany()
            .HasForeignKey(x => x.BrandId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
