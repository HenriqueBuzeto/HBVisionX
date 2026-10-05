using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations
{
    public class PurchaseReconciliationReceiptConfiguration : IEntityTypeConfiguration<PurchaseReconciliationReceipt>
    {
        public void Configure(EntityTypeBuilder<PurchaseReconciliationReceipt> builder)
        {
            builder.ToTable("purchase_reconciliation_receipts");
            builder.HasKey(x => x.Id);

            // Constraint: UNIQUE (TenantId, PurchaseReconciliationId, PurchaseReceiptId)
            builder.HasIndex(x => new { x.TenantId, x.PurchaseReconciliationId, x.PurchaseReceiptId }).IsUnique();
        }
    }

    public class PurchaseReconciliationPurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseReconciliationPurchaseOrder>
    {
        public void Configure(EntityTypeBuilder<PurchaseReconciliationPurchaseOrder> builder)
        {
            builder.ToTable("purchase_reconciliation_purchase_orders");
            builder.HasKey(x => x.Id);

            // Constraint: UNIQUE (TenantId, PurchaseReconciliationId, PurchaseOrderId)
            builder.HasIndex(x => new { x.TenantId, x.PurchaseReconciliationId, x.PurchaseOrderId }).IsUnique();
        }
    }
}
