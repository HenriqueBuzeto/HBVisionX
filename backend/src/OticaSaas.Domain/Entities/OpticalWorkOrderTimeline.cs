using System;

namespace OticaSaas.Domain.Entities;

public class OpticalWorkOrderTimeline : AuditableEntity
{
    public Guid BranchId { get; set; }
    public Guid OpticalWorkOrderId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string? MetadataJson { get; set; }

    public OpticalWorkOrder? OpticalWorkOrder { get; set; }
}
