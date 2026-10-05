using MediatR;
using OticaSaas.Application.Modules.SalesOrders.DTOs;
using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Modules.SalesOrders.Commands;

public class CreateSalesOrderCommand : IRequest<Guid>
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? SellerId { get; set; }
    
    public string? Notes { get; set; }
    
    public List<SalesOrderItemDto> Items { get; set; } = new();
}


