using OticaSaas.Application.Common;
using System;

namespace OticaSaas.Application.Features.Purchases.Reconciliations.Commands
{
    public class RecalculateCostCompositionCommand : ICommand<Result>
    {
        public Guid ReconciliationId { get; set; }
        public int ExpectedVersion { get; set; }
    }
}
