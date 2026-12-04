using MediatR;
using System;

namespace OticaSaas.Application.Modules.Commissions.Commands;

public class ApproveCommissionsCommand : IRequest<int>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public string CompetencyPeriod { get; set; } = string.Empty; // YYYY-MM
    public Guid? SellerId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
}

public class SettleCommissionBatchCommand : IRequest<Guid>
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public string CompetencyPeriod { get; set; } = string.Empty;
    public Guid SellerId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string? PaymentReference { get; set; }
}

