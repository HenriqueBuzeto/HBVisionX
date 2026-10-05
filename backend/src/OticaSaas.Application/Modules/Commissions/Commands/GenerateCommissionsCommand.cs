using MediatR;
using System;

namespace OticaSaas.Application.Modules.Commissions.Commands;

public class GenerateCommissionsCommand : IRequest<Unit>
{
    public Guid TenantId { get; set; }
    public Guid SaleId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SellerId { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
}
