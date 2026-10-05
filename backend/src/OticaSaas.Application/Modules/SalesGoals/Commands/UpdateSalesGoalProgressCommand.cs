using MediatR;
using System;

namespace OticaSaas.Application.Modules.SalesGoals.Commands;

public class UpdateSalesGoalProgressCommand : IRequest<Unit>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? SellerId { get; set; }
    public string CompetencyPeriod { get; set; } = string.Empty;
    
    public decimal DeltaAmount { get; set; } // Positive for Sales, Negative for Returns/Cancellations
    
    public Guid? SourceSaleId { get; set; }
    public Guid? SourceReturnId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;

    public Guid SellerUserId { get; set; }
    public DateTimeOffset? Date { get; set; }
    public Guid ReferenceId { get; set; }
    public string ReferenceType { get; set; } = string.Empty;
}
