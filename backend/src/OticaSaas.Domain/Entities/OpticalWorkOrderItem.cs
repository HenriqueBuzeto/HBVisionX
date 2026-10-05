using System;

namespace OticaSaas.Domain.Entities;

public class OpticalWorkOrderItem : AuditableEntity
{
    public Guid OpticalWorkOrderId { get; set; }
    public Guid? ProductId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string ItemType { get; set; } = "other"; // frame, lens, treatment, service, other

    public OpticalWorkOrder? OpticalWorkOrder { get; set; }
    public Product? Product { get; set; }
}
