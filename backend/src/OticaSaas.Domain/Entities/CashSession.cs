namespace OticaSaas.Domain.Entities;

public class CashSession : BaseEntity, OticaSaas.Domain.Common.ITenantScopedEntity
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }

    public string CashId { get; set; } = string.Empty;
    public string? CashLabel { get; set; }
    public string? OperatorUserId { get; set; }
    public string? OperatorName { get; set; }
    public string? Shift { get; set; }
    public Dictionary<string, long>? InitialByMethodCents { get; set; }

    public Guid? OpenedBy { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public Guid? ClosedBy { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal OpeningAmount { get; set; }
    public decimal? ClosingAmount { get; set; }
    public string? Notes { get; set; }

    public Branch Branch { get; set; } = null!;
    public ICollection<CashMovement> Movements { get; set; } = [];
}
