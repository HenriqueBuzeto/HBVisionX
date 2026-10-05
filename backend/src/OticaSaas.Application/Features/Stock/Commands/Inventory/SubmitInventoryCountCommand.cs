using System;
using MediatR;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class SubmitInventoryCountCommand : IRequest<bool>
{
    public Guid InventoryId { get; set; }
    
    // Identified by product
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    
    // Or identified directly by InventoryItemId (if known)
    public Guid? InventoryItemId { get; set; }
    
    public decimal CountedQuantity { get; set; }
    public bool IsUnexpectedItem { get; set; }
    
    public string? Notes { get; set; }
    
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
}
