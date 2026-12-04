using System;

namespace OticaSaas.Domain.Entities;

public class OpticalConditionalEvent : AuditableEntity
{
    public Guid OpticalConditionalId { get; set; }
    public string EventType { get; set; } = string.Empty; // CREATED, DISPATCHED, RETURNED, CONVERTED, OVERDUE, CANCELLED
    public string Description { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string? MetadataJson { get; set; }

    public OpticalConditional OpticalConditional { get; set; } = null!;
}
