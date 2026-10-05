using OticaSaas.Application.Common;
using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Features.Purchases.Reconciliations.Commands
{
    public class ApplyCostApportionmentCommand : ICommand<Result>
    {
        public Guid ReconciliationId { get; set; }
        public string CostType { get; set; } = string.Empty; // FREIGHT, INSURANCE, OTHER_EXPENSE, GLOBAL_DISCOUNT, GLOBAL_BONUS
        public string AllocationMethod { get; set; } = string.Empty; // BY_VALUE, BY_QUANTITY, BY_WEIGHT, MANUAL
        public decimal SourceAmount { get; set; }
        
        public List<ManualAllocationDto>? ManualAllocations { get; set; }
        
        public int ExpectedVersion { get; set; }
    }

    public class ManualAllocationDto
    {
        public Guid ReconciliationItemId { get; set; }
        public decimal Amount { get; set; }
    }
}
