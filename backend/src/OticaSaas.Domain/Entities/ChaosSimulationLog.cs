using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class ChaosSimulationLog
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string SimulatedComponent { get; set; } = string.Empty; // db, redis, sms_provider, worker

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = string.Empty; // triggered, recovered, failed

    public long DurationMs { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
