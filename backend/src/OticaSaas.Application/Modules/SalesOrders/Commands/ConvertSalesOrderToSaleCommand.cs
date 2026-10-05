using MediatR;
using System;

namespace OticaSaas.Application.Modules.SalesOrders.Commands;

public class ConvertSalesOrderToSaleCommand : IRequest<Guid>
{
    public Guid SalesOrderId { get; set; }
    public long Version { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
}
