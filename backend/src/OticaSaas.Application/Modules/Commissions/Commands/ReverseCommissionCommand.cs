using MediatR;
using System;

namespace OticaSaas.Application.Modules.Commissions.Commands;

public class ReverseCommissionCommand : IRequest<Unit>
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid OriginalSaleId { get; set; }
    public Guid? SaleItemId { get; set; } // If null, applies to all items in sale
    public Guid? SourceReturnId { get; set; }
    public string AdjustmentType { get; set; } = string.Empty;
    public decimal ReversalAmount { get; set; } // Amount to reverse per item if specified, or total proportionally
    public string IdempotencyKey { get; set; } = string.Empty;
}
