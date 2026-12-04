using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class OpticalConditionalConfiguration : IEntityTypeConfiguration<OpticalConditional>
{
    public void Configure(EntityTypeBuilder<OpticalConditional> builder)
    {
        builder.ToTable("optical_conditionals");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.ConditionalNumber).HasMaxLength(50).IsRequired();
        builder.Property(c => c.BranchId).IsRequired();
        builder.Property(c => c.WarehouseId).IsRequired();
        builder.Property(c => c.CustomerId).IsRequired();
        builder.Property(c => c.ResponsibleUserId).IsRequired();

        builder.Property(c => c.Status).HasMaxLength(50).IsRequired().HasDefaultValue("DRAFT");
        builder.Property(c => c.FiscalFramework).HasMaxLength(50).IsRequired().HasDefaultValue("INTERNAL_DISPENSED");
        builder.Property(c => c.FiscalStatus).HasMaxLength(50).IsRequired().HasDefaultValue("NOT_REQUIRED");
        builder.Property(c => c.FiscalDocumentKey).HasMaxLength(60);
        builder.Property(c => c.TermAcceptedHash).HasMaxLength(128);
        builder.Property(c => c.Notes).HasMaxLength(1000);
        builder.Property(c => c.Version).IsConcurrencyToken();

        builder.HasOne(c => c.Branch)
               .WithMany()
               .HasForeignKey(c => c.BranchId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Warehouse)
               .WithMany()
               .HasForeignKey(c => c.WarehouseId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Customer)
               .WithMany()
               .HasForeignKey(c => c.CustomerId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.FiscalDocument)
               .WithMany()
               .HasForeignKey(c => c.FiscalDocumentId)
               .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(c => c.Items)
               .WithOne(i => i.OpticalConditional)
               .HasForeignKey(i => i.OpticalConditionalId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Events)
               .WithOne(e => e.OpticalConditional)
               .HasForeignKey(e => e.OpticalConditionalId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(c => new { c.TenantId, c.ConditionalNumber }).IsUnique();
        builder.HasIndex(c => new { c.TenantId, c.Status });
        builder.HasIndex(c => new { c.TenantId, c.CustomerId });
        builder.HasIndex(c => new { c.TenantId, c.DueDate });
    }
}

public class OpticalConditionalItemConfiguration : IEntityTypeConfiguration<OpticalConditionalItem>
{
    public void Configure(EntityTypeBuilder<OpticalConditionalItem> builder)
    {
        builder.ToTable("optical_conditional_items");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.OpticalConditionalId).IsRequired();
        builder.Property(i => i.ProductId).IsRequired();

        builder.Property(i => i.DeliveredQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(i => i.ReturnedQuantity).HasPrecision(18, 4).IsRequired().HasDefaultValue(0);
        builder.Property(i => i.ConvertedQuantity).HasPrecision(18, 4).IsRequired().HasDefaultValue(0);
        builder.Property(i => i.DamagedQuantity).HasPrecision(18, 4).IsRequired().HasDefaultValue(0);

        builder.Property(i => i.ReferencePrice).HasPrecision(18, 4).IsRequired();
        builder.Property(i => i.UnitCost).HasPrecision(18, 4);
        builder.Property(i => i.ReturnInspectionNotes).HasMaxLength(500);

        builder.HasOne(i => i.Product)
               .WithMany()
               .HasForeignKey(i => i.ProductId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.ProductVariant)
               .WithMany()
               .HasForeignKey(i => i.ProductVariantId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(i => new { i.TenantId, i.OpticalConditionalId });
    }
}

public class OpticalConditionalEventConfiguration : IEntityTypeConfiguration<OpticalConditionalEvent>
{
    public void Configure(EntityTypeBuilder<OpticalConditionalEvent> builder)
    {
        builder.ToTable("optical_conditional_events");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.OpticalConditionalId).IsRequired();
        builder.Property(e => e.EventType).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(500).IsRequired();
        builder.Property(e => e.MetadataJson).HasMaxLength(2000);

        builder.HasIndex(e => new { e.TenantId, e.OpticalConditionalId });
    }
}
