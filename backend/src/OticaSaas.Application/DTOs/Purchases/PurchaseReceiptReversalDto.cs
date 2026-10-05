using System;

namespace OticaSaas.Application.DTOs.Purchases;

public class PurchaseReceiptReversalDto
{
    public Guid Id { get; set; }
    public Guid PurchaseReceiptId { get; set; }
    public Guid PostingId { get; set; }
    public string Reason { get; set; } = string.Empty;
    
    public Guid ExecutedBy { get; set; }
    public DateTimeOffset ExecutedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
}
