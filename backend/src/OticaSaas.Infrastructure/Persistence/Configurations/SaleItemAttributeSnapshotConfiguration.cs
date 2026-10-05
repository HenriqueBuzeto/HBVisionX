using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations;

public class SaleItemAttributeSnapshotConfiguration : IEntityTypeConfiguration<SaleItemAttributeSnapshot>
{
    public void Configure(EntityTypeBuilder<SaleItemAttributeSnapshot> builder)
    {
        builder.ToTable("sale_item_attribute_snapshots");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.AttributeType).HasColumnType("text").IsRequired();
        builder.Property(x => x.AttributeName).HasColumnType("text").IsRequired();
        builder.Property(x => x.CapturedAt).HasDefaultValueSql("now()");

        // Append-only unique index
        builder.HasIndex(x => new { x.TenantId, x.SaleItemId, x.AttributeType, x.AttributeId })
            .HasDatabaseName("ux_sale_item_attribute_snapshots_unique")
            .IsUnique();

        // Foreign Key com ON DELETE RESTRICT (proteger evidência histórica)
        builder.HasOne(x => x.SaleItem)
            .WithMany(x => x.AttributeSnapshots)
            .HasForeignKey(x => x.SaleItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_sale_item_attribute_snapshots_type", "attribute_type IN ('FRAME_MATERIAL', 'LENS_TREATMENT')");
        });
    }
}
