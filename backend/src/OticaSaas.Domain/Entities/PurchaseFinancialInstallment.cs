using System;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseFinancialInstallment : AuditableEntity
    {
        public Guid PurchaseFinancialPlanId { get; set; }
        
        public int Sequence { get; set; }
        public DateTimeOffset DueDate { get; set; }
        public decimal Amount { get; set; }
        
        public Guid? PaymentMethodId { get; set; }
        public Guid? FinancialAccountId { get; set; }
        
        public string? Notes { get; set; }

        public PurchaseFinancialPlan Plan { get; set; } = null!;
    }
}
