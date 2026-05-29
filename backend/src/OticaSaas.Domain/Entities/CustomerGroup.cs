namespace OticaSaas.Domain.Entities;

public sealed class CustomerGroup : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public decimal? DefaultDiscountPercentage { get; set; }

    public bool Active { get; set; } = true;
}
