using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence.Configurations
{
    public class PurchaseFinancialPlanConfiguration : IEntityTypeConfiguration<PurchaseFinancialPlan>
    {
        public void Configure(EntityTypeBuilder<PurchaseFinancialPlan> builder)
        {
            builder.ToTable("purchase_financial_plans");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Status).HasMaxLength(50).IsRequired();
            builder.Property(x => x.PaymentTermType).HasMaxLength(50).IsRequired();
            builder.Property(x => x.PlanHash).HasMaxLength(255);
            builder.Property(x => x.InvalidationReason).HasMaxLength(1000);

            // Precision for financials
            builder.Property(x => x.GrossAmount).HasPrecision(18, 2);
            builder.Property(x => x.AdditionalExpensesAmount).HasPrecision(18, 2);
            builder.Property(x => x.DiscountAmount).HasPrecision(18, 2);
            builder.Property(x => x.BonusAmount).HasPrecision(18, 2);
            builder.Property(x => x.NetPayableAmount).HasPrecision(18, 2);

            builder.HasOne(x => x.Reconciliation)
                .WithOne(x => x.FinancialPlan)
                .HasForeignKey<PurchaseFinancialPlan>(x => x.PurchaseReconciliationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.Installments)
                .WithOne(x => x.Plan)
                .HasForeignKey(x => x.PurchaseFinancialPlanId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(x => x.History)
                .WithOne(x => x.Plan)
                .HasForeignKey(x => x.PurchaseFinancialPlanId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(x => new { x.TenantId, x.PurchaseReconciliationId }).IsUnique();
        }
    }
    
    public class PurchaseFinancialInstallmentConfiguration : IEntityTypeConfiguration<PurchaseFinancialInstallment>
    {
        public void Configure(EntityTypeBuilder<PurchaseFinancialInstallment> builder)
        {
            builder.ToTable("purchase_financial_installments");

            builder.HasKey(x => x.Id);
            
            builder.Property(x => x.Notes).HasMaxLength(1000);
            builder.Property(x => x.Amount).HasPrecision(18, 2);

            builder.HasIndex(x => new { x.PurchaseFinancialPlanId, x.Sequence }).IsUnique();
        }
    }
    
    public class PurchaseFinancialPlanHistoryConfiguration : IEntityTypeConfiguration<PurchaseFinancialPlanHistory>
    {
        public void Configure(EntityTypeBuilder<PurchaseFinancialPlanHistory> builder)
        {
            builder.ToTable("purchase_financial_plan_history");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
            builder.Property(x => x.Details).HasMaxLength(2000);
        }
    }
}
