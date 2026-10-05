using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations
{
    public class PurchaseReconciliationItemConfiguration : IEntityTypeConfiguration<PurchaseReconciliationItem>
    {
        public void Configure(EntityTypeBuilder<PurchaseReconciliationItem> builder)
        {
            builder.ToTable("purchase_reconciliation_items");
            builder.HasKey(x => x.Id);

            // Precision for quantities (18, 6)
            builder.Property(x => x.OrderedQuantity).HasColumnType("decimal(18,6)");
            builder.Property(x => x.InvoicedQuantity).HasColumnType("decimal(18,6)");
            builder.Property(x => x.ReceivedQuantity).HasColumnType("decimal(18,6)");
            builder.Property(x => x.AcceptedQuantity).HasColumnType("decimal(18,6)");
            builder.Property(x => x.QuarantineQuantity).HasColumnType("decimal(18,6)");
            builder.Property(x => x.RejectedQuantity).HasColumnType("decimal(18,6)");
            builder.Property(x => x.RecognizedQuantity).HasColumnType("decimal(18,6)");

            // Precision for prices (18, 6)
            builder.Property(x => x.OrderedUnitPrice).HasColumnType("decimal(18,6)");
            builder.Property(x => x.InvoicedUnitPrice).HasColumnType("decimal(18,6)");
            builder.Property(x => x.RecognizedUnitPrice).HasColumnType("decimal(18,6)");
            builder.Property(x => x.FinalUnitCost).HasColumnType("decimal(18,6)");

            // Weight
            builder.Property(x => x.UnitWeightSnapshot).HasColumnType("decimal(18,6)");
            builder.Property(x => x.TotalWeightSnapshot).HasColumnType("decimal(18,6)");

            // Cost Composition
            builder.Property(x => x.BaseItemAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.AllocatedFreight).HasColumnType("decimal(18,6)");
            builder.Property(x => x.AllocatedInsurance).HasColumnType("decimal(18,6)");
            builder.Property(x => x.AllocatedOtherExpenses).HasColumnType("decimal(18,6)");
            builder.Property(x => x.AllocatedGlobalDiscount).HasColumnType("decimal(18,6)");
            builder.Property(x => x.AllocatedBonus).HasColumnType("decimal(18,6)");
            builder.Property(x => x.FinalItemAcquisitionCost).HasColumnType("decimal(18,2)");
            builder.Property(x => x.FinalUnitCost).HasColumnType("decimal(18,6)");

            // Conversion factors (18,6)
            builder.Property(x => x.ConversionFactorSnapshot).HasColumnType("decimal(18,6)");

            builder.HasMany(x => x.Receipts)
                .WithOne(x => x.PurchaseReconciliationItem)
                .HasForeignKey(x => x.PurchaseReconciliationItemId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.Divergences)
                .WithOne(x => x.PurchaseReconciliationItem)
                .HasForeignKey(x => x.PurchaseReconciliationItemId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.CostAllocations)
                .WithOne(x => x.PurchaseReconciliationItem)
                .HasForeignKey(x => x.PurchaseReconciliationItemId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class PurchaseReconciliationItemReceiptConfiguration : IEntityTypeConfiguration<PurchaseReconciliationItemReceipt>
    {
        public void Configure(EntityTypeBuilder<PurchaseReconciliationItemReceipt> builder)
        {
            builder.ToTable("purchase_reconciliation_item_receipts");
            builder.HasKey(x => x.Id);

            builder.Property(x => x.ReceivedQuantity).HasColumnType("decimal(18,6)");
            builder.Property(x => x.AcceptedQuantity).HasColumnType("decimal(18,6)");
            builder.Property(x => x.QuarantineQuantity).HasColumnType("decimal(18,6)");
            builder.Property(x => x.RejectedQuantity).HasColumnType("decimal(18,6)");
        }
    }
}
