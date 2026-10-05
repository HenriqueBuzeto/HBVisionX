using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs.Purchases;

public class UpdatePurchaseReceiptDto
{
    public long Version { get; set; }
    public Guid? CarrierId { get; set; }
    public int VolumesCount { get; set; }
    public string? Notes { get; set; }
    public List<CreatePurchaseReceiptItemDto> Items { get; set; } = new();
}
