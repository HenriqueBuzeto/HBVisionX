using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class MessageAnalytics
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Channel { get; set; } = string.Empty;

    public int OpenedCount { get; set; } = 0;
    public int ClickedCount { get; set; } = 0;
    public int DeliveredCount { get; set; } = 0;
    public int ConversionCount { get; set; } = 0;

    [Required]
    [MaxLength(100)]
    public string EventType { get; set; } = string.Empty;

    public DateOnly RecordedDate { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
}
