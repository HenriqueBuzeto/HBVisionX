using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class OpticalFrameAttributesConfiguration :
    IEntityTypeConfiguration<FrameMaterial>,
    IEntityTypeConfiguration<CatalogColor>,
    IEntityTypeConfiguration<FrameShape>,
    IEntityTypeConfiguration<CatalogGender>,
    IEntityTypeConfiguration<FrameMountType>,
    IEntityTypeConfiguration<FrameMaterialAssignment>
{
    public void Configure(EntityTypeBuilder<FrameMaterial> builder)
    {
        builder.ToTable("frame_materials");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.NormalizedName).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_frame_materials_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName }).HasDatabaseName("ux_frame_materials_tenant_name").IsUnique().HasFilter("\"deleted_at\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<CatalogColor> builder)
    {
        builder.ToTable("catalog_colors");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.NormalizedName).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_catalog_colors_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName }).HasDatabaseName("ux_catalog_colors_tenant_name").IsUnique().HasFilter("\"deleted_at\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<FrameShape> builder)
    {
        builder.ToTable("frame_shapes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.NormalizedName).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_frame_shapes_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName }).HasDatabaseName("ux_frame_shapes_tenant_name").IsUnique().HasFilter("\"deleted_at\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<CatalogGender> builder)
    {
        builder.ToTable("catalog_genders");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.Code).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_catalog_genders_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.Code }).HasDatabaseName("ux_catalog_genders_tenant_code").IsUnique().HasFilter("\"deleted_at\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<FrameMountType> builder)
    {
        builder.ToTable("frame_mount_types");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.NormalizedName).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_frame_mount_types_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName }).HasDatabaseName("ux_frame_mount_types_tenant_name").IsUnique().HasFilter("\"deleted_at\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<FrameMaterialAssignment> builder)
    {
        builder.ToTable("frame_material_assignments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.IsMain).HasDefaultValue(true);

        builder.HasIndex(x => new { x.TenantId, x.FrameId, x.MaterialId })
            .HasDatabaseName("ux_frame_material_assignments_unique")
            .IsUnique();

        builder.HasOne(x => x.Frame)
            .WithMany(x => x.MaterialAssignments)
            .HasForeignKey(x => x.FrameId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Material)
            .WithMany()
            .HasForeignKey(x => x.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
