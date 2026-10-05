using MediatR;
using System;

namespace OticaSaas.Application.Modules.SalesGoals.Commands;

public class CreateSalesGoalCommand : IRequest<Guid>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? SellerId { get; set; }
    
    public string CompetencyPeriod { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; }
    
    public DateTimeOffset? ValidFrom { get; set; }
    public DateTimeOffset? ValidUntil { get; set; }
    
    public string IdempotencyKey { get; set; } = string.Empty;
}
