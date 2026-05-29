namespace OticaSaas.Domain.Entities;

public sealed class DiscountTable : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public string Scope { get; set; } = "commercial";

    public string DiscountType { get; set; } = "percentage";
    public decimal? DiscountValue { get; set; }

    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidUntil { get; set; }

    public bool IsCumulative { get; set; }
    public bool RequiresApproval { get; set; }

    public bool Active { get; set; } = true;

    public ICollection<DiscountTableRule> Rules { get; set; } = [];
}
