using OticaSaas.Application.Common;
using System;

namespace OticaSaas.Application.Features.Purchases.Reconciliations.Commands
{
    public class ConfirmCostCompositionCommand : ICommand<Result>
    {
        public Guid ReconciliationId { get; set; }
        public int ExpectedVersion { get; set; }
        public string CostCompositionHash { get; set; } = string.Empty;
        public string IdempotencyKey { get; set; } = string.Empty;
    }
}
