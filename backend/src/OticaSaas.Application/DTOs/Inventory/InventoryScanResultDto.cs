using System;

namespace OticaSaas.Application.DTOs.Inventory;

public class InventoryScanResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public Guid InventoryId { get; set; }
    public Guid InventoryItemId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public string? BrandName { get; set; }
    public string? ModelName { get; set; }
    public string? Color { get; set; }
    public decimal ScannedQuantity { get; set; }
    public decimal TotalItemCountedQuantity { get; set; }
    public int AttemptNumber { get; set; }
    public bool IsUnexpectedItem { get; set; }
    public string? OperationId { get; set; }
    public DateTimeOffset Timestamp { get; set; }
}

