using System;

namespace OticaSaas.Application.DTOs.Purchases;

public class PurchaseReceiptStatusHistoryDto
{
    public Guid Id { get; set; }
    public Guid PurchaseReceiptId { get; set; }
    public string? PreviousStatus { get; set; }
    public string NextStatus { get; set; } = string.Empty;
    public Guid ChangedBy { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public string? Reason { get; set; }
    public long ReceiptVersion { get; set; }
}
