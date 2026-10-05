using System;

namespace OticaSaas.Domain.Entities;

public sealed class OperationalScoreSnapshot : BaseEntity
{
    public double Score { get; set; }
    public double AvailabilityScore { get; set; }
    public double ErrorRateScore { get; set; }
    public double DbHealthScore { get; set; }
    public double QueueHealthScore { get; set; }
    public double BillingHealthScore { get; set; }
    public double BackupHealthScore { get; set; }
    public double MigrationHealthScore { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
