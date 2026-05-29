namespace OticaSaas.Domain.Entities;

public sealed class FiscalJob : AuditableEntity
{
    public Guid BranchId { get; set; }

    public Guid FiscalDocumentId { get; set; }

    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";

    public int Attempts { get; set; }
    public int MaxAttempts { get; set; } = 10;
    public DateTimeOffset? NextAttemptAt { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTimeOffset? LockedAt { get; set; }
    public string? LockedBy { get; set; }

    public FiscalDocument? FiscalDocument { get; set; }
}
