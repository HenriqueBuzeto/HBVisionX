using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class OpticalLensAttributesConfiguration :
    IEntityTypeConfiguration<LensManufacturer>,
    IEntityTypeConfiguration<LensLine>,
    IEntityTypeConfiguration<LensDesign>,
    IEntityTypeConfiguration<LensMaterial>,
    IEntityTypeConfiguration<LensRefractiveIndex>,
    IEntityTypeConfiguration<LensTreatment>,
    IEntityTypeConfiguration<LensTreatmentAssignment>
{
    public void Configure(EntityTypeBuilder<LensManufacturer> builder)
    {
        builder.ToTable("lens_manufacturers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.NormalizedName).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_lens_manufacturers_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName }).HasDatabaseName("ux_lens_manufacturers_tenant_name").IsUnique().HasFilter("\"deleted_at\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<LensLine> builder)
    {
        builder.ToTable("lens_lines");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.NormalizedName).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_lens_lines_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.ManufacturerId, x.NormalizedName }).HasDatabaseName("ux_lens_lines_tenant_mfg_name").IsUnique().HasFilter("\"deleted_at\" IS NULL");

        builder.HasOne(x => x.Manufacturer)
            .WithMany()
            .HasForeignKey(x => x.ManufacturerId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<LensDesign> builder)
    {
        builder.ToTable("lens_designs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.NormalizedName).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_lens_designs_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName }).HasDatabaseName("ux_lens_designs_tenant_name").IsUnique().HasFilter("\"deleted_at\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<LensMaterial> builder)
    {
        builder.ToTable("lens_materials");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.NormalizedName).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.DefaultIndex).HasPrecision(5, 3);
        builder.Property(x => x.AbbeValue).HasPrecision(5, 2);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_lens_materials_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName }).HasDatabaseName("ux_lens_materials_tenant_name").IsUnique().HasFilter("\"deleted_at\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<LensRefractiveIndex> builder)
    {
        builder.ToTable("lens_refractive_indexes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Value).HasPrecision(5, 3).IsRequired();
        builder.Property(x => x.Label).IsRequired();
        builder.Property(x => x.SortOrder).HasDefaultValue(0);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_lens_refractive_indexes_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.Value }).HasDatabaseName("ux_lens_refractive_indexes_tenant_value").IsUnique().HasFilter("\"deleted_at\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<LensTreatment> builder)
    {
        builder.ToTable("lens_treatments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.NormalizedName).IsRequired().HasDefaultValue(string.Empty);
        builder.Property(x => x.Category).IsRequired().HasDefaultValue("ANTI_REFLECTIVE");
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.Property(x => x.Version).IsConcurrencyToken().HasDefaultValue(1);
        builder.Property(x => x.CreatedAt).HasDefaultValueSql("now()");
        builder.Property(x => x.UpdatedAt).HasDefaultValueSql("now()");

        builder.HasIndex(x => new { x.TenantId, x.Id }).HasDatabaseName("ux_lens_treatments_tenant_id").IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.NormalizedName }).HasDatabaseName("ux_lens_treatments_tenant_name").IsUnique().HasFilter("\"deleted_at\" IS NULL");
        builder.ToTable(t => t.HasCheckConstraint("ck_lens_treatments_category", "category IN ('ANTI_REFLECTIVE', 'BLUE_FILTER', 'PHOTOSENSITIVE', 'POLARIZED', 'UV_PROTECTION', 'TINTING')"));
    }

    public void Configure(EntityTypeBuilder<LensTreatmentAssignment> builder)
    {
        builder.ToTable("lens_treatment_assignments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.HasIndex(x => new { x.TenantId, x.LensId, x.TreatmentId })
            .HasDatabaseName("ux_lens_treatment_assignments_unique")
            .IsUnique();

        builder.HasOne(x => x.Lens)
            .WithMany(x => x.TreatmentAssignments)
            .HasForeignKey(x => x.LensId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Treatment)
            .WithMany()
            .HasForeignKey(x => x.TreatmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
