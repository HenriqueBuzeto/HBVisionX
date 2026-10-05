using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations
{
    public class PurchaseReconciliationConfiguration : IEntityTypeConfiguration<PurchaseReconciliation>
    {
        public void Configure(EntityTypeBuilder<PurchaseReconciliation> builder)
        {
            builder.ToTable("purchase_reconciliations");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.InvoiceFreightAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.RecognizedFreightAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.InvoiceInsuranceAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.RecognizedInsuranceAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.InvoiceOtherExpensesAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.RecognizedOtherExpensesAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.InvoiceDiscountAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.RecognizedDiscountAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.RecognizedBonusAmount).HasColumnType("decimal(18,2)");

            builder.Property(x => x.TotalRecognizedAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.FinalAcquisitionCost).HasColumnType("decimal(18,2)");

            // Unique indexes
            builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Number }).IsUnique();
            builder.HasIndex(x => new { x.TenantId, x.SupplierInvoiceId, x.ReconciliationCycle }).IsUnique();
            
            // Search indexes
            builder.HasIndex(x => new { x.TenantId, x.BranchId, x.Status });
            builder.HasIndex(x => new { x.TenantId, x.SupplierId });
            builder.HasIndex(x => new { x.TenantId, x.CreatedAt });
            builder.HasIndex(x => new { x.TenantId, x.UpdatedAt });
            builder.HasIndex(x => new { x.TenantId, x.Status, x.UpdatedAt });

            // Ignore Future DB constraints if any, handled in code
            builder.Property(x => x.FiscalMetadataJson).HasColumnType("jsonb");

            // Navigation properties
            builder.HasMany(x => x.PurchaseOrders)
                .WithOne(x => x.PurchaseReconciliation)
                .HasForeignKey(x => x.PurchaseReconciliationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.Receipts)
                .WithOne(x => x.PurchaseReconciliation)
                .HasForeignKey(x => x.PurchaseReconciliationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.Items)
                .WithOne(x => x.PurchaseReconciliation)
                .HasForeignKey(x => x.PurchaseReconciliationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.Divergences)
                .WithOne(x => x.PurchaseReconciliation)
                .HasForeignKey(x => x.PurchaseReconciliationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.History)
                .WithOne(x => x.PurchaseReconciliation)
                .HasForeignKey(x => x.PurchaseReconciliationId)
                .OnDelete(DeleteBehavior.Cascade);
                
            builder.HasMany(x => x.CostAllocations)
                .WithOne(x => x.PurchaseReconciliation)
                .HasForeignKey(x => x.PurchaseReconciliationId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
