using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations
{
    public class PurchaseReconciliationDivergenceConfiguration : IEntityTypeConfiguration<PurchaseReconciliationDivergence>
    {
        public void Configure(EntityTypeBuilder<PurchaseReconciliationDivergence> builder)
        {
            builder.ToTable("purchase_reconciliation_divergences");
            builder.HasKey(x => x.Id);
        }
    }

    public class PurchaseReconciliationHistoryConfiguration : IEntityTypeConfiguration<PurchaseReconciliationHistory>
    {
        public void Configure(EntityTypeBuilder<PurchaseReconciliationHistory> builder)
        {
            builder.ToTable("purchase_reconciliation_history");
            builder.HasKey(x => x.Id);
            
            builder.Property(x => x.MetadataJson).HasColumnType("jsonb");
        }
    }

    public class PurchaseCostAllocationConfiguration : IEntityTypeConfiguration<PurchaseCostAllocation>
    {
        public void Configure(EntityTypeBuilder<PurchaseCostAllocation> builder)
        {
            builder.ToTable("purchase_cost_allocations");
            builder.HasKey(x => x.Id);

            // Precision for currency amounts
            builder.Property(x => x.SourceAmount).HasColumnType("decimal(18,2)");
            builder.Property(x => x.AllocatedAmount).HasColumnType("decimal(18,6)");
            builder.Property(x => x.CalculatedRawAmount).HasColumnType("decimal(18,6)");
            builder.Property(x => x.FractionalRemainder).HasColumnType("decimal(18,6)");
            builder.Property(x => x.ManualAmount).HasColumnType("decimal(18,2)");
            
            // Precision for basis / percentages
            builder.Property(x => x.AllocationBasisValue).HasColumnType("decimal(18,6)");
        }
    }
}
