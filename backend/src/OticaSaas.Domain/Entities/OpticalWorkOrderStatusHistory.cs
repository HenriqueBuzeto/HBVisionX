using System;

namespace OticaSaas.Domain.Entities;

public class OpticalWorkOrderStatusHistory : BaseEntity
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid OpticalWorkOrderId { get; set; }
    public string? PreviousStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public Guid ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }

    public OpticalWorkOrder? OpticalWorkOrder { get; set; }
}
