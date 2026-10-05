using MediatR;
using System;

namespace OticaSaas.Application.Modules.SalesOrders.Commands;

public class ConfirmSalesOrderCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
    public long Version { get; set; }
}
