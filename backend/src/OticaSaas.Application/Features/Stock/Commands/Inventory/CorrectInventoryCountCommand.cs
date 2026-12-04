using System;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class CorrectInventoryCountCommand : IRequest<InventoryScanResultDto>
{
    public Guid InventoryId { get; set; }
    public Guid? InventoryItemId { get; set; }
    public string? Barcode { get; set; }
    public decimal TargetQuantity { get; set; }
    public string Reason { get; set; } = string.Empty;

    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
}

