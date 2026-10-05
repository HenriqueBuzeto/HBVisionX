using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class ProviderHealthStatus
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string ProviderName { get; set; } = string.Empty;

    public bool IsAvailable { get; set; }
    public long LatencyMs { get; set; }
    public DateTimeOffset LastCheckedAt { get; set; }
    public string? ErrorMessage { get; set; }
}
