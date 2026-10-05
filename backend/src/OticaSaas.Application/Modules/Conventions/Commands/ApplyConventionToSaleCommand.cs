using MediatR;
using System;

namespace OticaSaas.Application.Modules.Conventions.Commands;

public class ApplyConventionToSaleCommand : IRequest<Guid>
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SaleId { get; set; }
    public Guid ConventionId { get; set; }
    
    // Matrícula or Customer identification explicitly applying the membership
    public Guid CustomerId { get; set; } 
    
    public string IdempotencyKey { get; set; } = string.Empty;
}
