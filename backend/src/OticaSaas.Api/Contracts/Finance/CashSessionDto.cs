namespace OticaSaas.Api.Contracts.Finance;

public sealed class CashSessionDto
{
    public string Id { get; set; } = string.Empty;
    public int Version { get; set; }
    public string BranchId { get; set; } = string.Empty;
    public string CashId { get; set; } = string.Empty;
    public string? CashLabel { get; set; }
    public string OperatorUserId { get; set; } = string.Empty;
    public string OperatorName { get; set; } = string.Empty;
    public string Status { get; set; } = "open";
    public string OpenedAt { get; set; } = string.Empty;
    public string OpenedBy { get; set; } = string.Empty;
    public string OpenedByUserId { get; set; } = string.Empty;
    public string? OpeningNote { get; set; }
    public string? Shift { get; set; }
    public Dictionary<string, long> InitialByMethodCents { get; set; } = new();

    public string? ClosedAt { get; set; }
    public string? ClosedBy { get; set; }
    public string? ClosedByUserId { get; set; }
    public string? ClosingNote { get; set; }

    public Dictionary<string, long>? ExpectedByMethodCents { get; set; }
    public Dictionary<string, long>? CountedByMethodCents { get; set; }
    public Dictionary<string, long>? DifferenceByMethodCents { get; set; }

    public bool? RequiresApproval { get; set; }
    public string? ApprovalStatus { get; set; }
    public string? ApprovalNote { get; set; }
    public string? StatusNote { get; set; }

    public List<object> Audit { get; set; } = new();
}
