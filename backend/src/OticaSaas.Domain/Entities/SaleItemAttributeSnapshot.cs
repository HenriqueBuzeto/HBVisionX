using System;

namespace OticaSaas.Domain.Entities;

public class SaleItemAttributeSnapshot : TenantEntity
{
    public Guid SaleItemId { get; set; }
    public string AttributeType { get; set; } = string.Empty; // FRAME_MATERIAL, LENS_TREATMENT
    public Guid AttributeId { get; set; }
    public string AttributeName { get; set; } = string.Empty;
    public DateTimeOffset CapturedAt { get; set; } = DateTimeOffset.UtcNow;

    public SaleItem? SaleItem { get; set; }
}
