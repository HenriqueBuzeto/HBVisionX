using System;
using MediatR;
using OticaSaas.Application.DTOs.Inventory;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class ScanInventoryBarcodeCommand : IRequest<InventoryScanResultDto>
{
    public Guid InventoryId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public string? OperationId { get; set; }
    public string? Notes { get; set; }

    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
}

