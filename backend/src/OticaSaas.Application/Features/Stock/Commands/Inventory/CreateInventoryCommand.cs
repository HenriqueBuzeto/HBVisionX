using System;
using System.Collections.Generic;
using MediatR;
using OticaSaas.Application.DTOs;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class CreateInventoryCommand : IRequest<Guid>
{
    public Guid BranchId { get; set; }
    public Guid? WarehouseId { get; set; }
    
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset? PlannedDate { get; set; }
    
    // Scope parameters
    public string ScopeType { get; set; } = string.Empty; // WAREHOUSE, CATEGORY, BRAND, SPECIFIC_PRODUCTS
    public Guid? CategoryId { get; set; }
    public Guid? BrandId { get; set; }
    public List<Guid>? ProductIds { get; set; }
    public bool IncludeItemsWithZeroBalance { get; set; }
    
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
}
