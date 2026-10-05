using MediatR;
using System;

namespace OticaSaas.Application.Modules.SalesOrders.Commands;

public class CancelSalesOrderCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
    public string Reason { get; set; } = string.Empty;
    public long Version { get; set; }
}
