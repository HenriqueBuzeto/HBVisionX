using System;

namespace OticaSaas.Domain.Entities;

public class ConsignmentAgreementItem : AuditableEntity
{
    public Guid ConsignmentAgreementId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }

    public decimal AgreedQuantity { get; set; }
    public decimal ReceivedOrShippedQuantity { get; set; }
    public decimal SoldQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }

    public decimal UnitAgreedPrice { get; set; }
    public decimal? UnitCost { get; set; }

    public ConsignmentAgreement ConsignmentAgreement { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public ProductVariant? ProductVariant { get; set; }
}
