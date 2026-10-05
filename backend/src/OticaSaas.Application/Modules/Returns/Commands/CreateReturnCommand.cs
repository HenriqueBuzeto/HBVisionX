using MediatR;
using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Modules.Returns.Commands;

public class CreateReturnCommand : IRequest<Guid>
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid UserId { get; set; }
    
    public Guid CustomerId { get; set; }
    public Guid SellerId { get; set; }
    public Guid OriginalSaleId { get; set; }
    
    public string? Reason { get; set; }
    public string? Notes { get; set; }
    
    public List<CreateReturnItemDto> Items { get; set; } = new();
}

public class CreateReturnItemDto
{
    public Guid OriginalSaleItemId { get; set; }
    public decimal Quantity { get; set; }
    public string InventoryDisposition { get; set; } = "RESTOCK";
}
