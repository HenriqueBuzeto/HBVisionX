using MediatR;
using System;

namespace OticaSaas.Application.Modules.SalesOrders.Commands;

public class ConvertQuoteToSalesOrderCommand : IRequest<Guid>
{
    public Guid QuoteId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? AssignedSellerId { get; set; }
    public long? Version { get; set; }
    public string? IdempotencyKey { get; set; }
}
