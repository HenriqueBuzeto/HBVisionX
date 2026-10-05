using System;

namespace OticaSaas.Domain.Entities
{
    public class PurchaseFinancialPlanHistory
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public Guid PurchaseFinancialPlanId { get; set; }
        
        public string Action { get; set; } = null!;
        public long Version { get; set; }
        public DateTimeOffset PerformedAt { get; set; }
        public Guid? PerformedBy { get; set; }
        
        public string? Details { get; set; }

        public PurchaseFinancialPlan Plan { get; set; } = null!;
    }
}
