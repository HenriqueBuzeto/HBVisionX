using System;

namespace OticaSaas.Domain.Entities;

public sealed class MigrationJobStateHistory : TenantEntity
{
    public Guid MigrationJobId { get; set; }
    public MigrationJobState OldState { get; set; }
    public MigrationJobState NewState { get; set; }
    public string? Reason { get; set; }
    public DateTimeOffset TransitionedAt { get; set; }
    public Guid TransitionedByUserId { get; set; }

    public MigrationJob? MigrationJob { get; set; }
}
