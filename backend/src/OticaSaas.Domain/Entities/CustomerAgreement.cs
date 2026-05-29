namespace OticaSaas.Domain.Entities;

public sealed class CustomerAgreement : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }

    public string DiscountType { get; set; } = "percentage";
    public decimal? DiscountValue { get; set; }

    public bool RequiresAuthorization { get; set; }
    public bool RequiresCardNumber { get; set; }

    public DateOnly? ValidityStart { get; set; }
    public DateOnly? ValidityEnd { get; set; }

    public decimal? MaxDiscountPercentage { get; set; }

    public bool Active { get; set; } = true;

    public ICollection<CustomerAgreementLink> Links { get; set; } = [];
}
