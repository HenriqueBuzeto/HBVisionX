using MediatR;
using OticaSaas.Application.Modules.SalesOrders.DTOs;
using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Modules.SalesOrders.Commands;

public class UpdateSalesOrderCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
    public long Version { get; set; }
    public Guid? CustomerId { get; set; }
    public string? Notes { get; set; }
    public List<SalesOrderItemDto> Items { get; set; } = new();
}
