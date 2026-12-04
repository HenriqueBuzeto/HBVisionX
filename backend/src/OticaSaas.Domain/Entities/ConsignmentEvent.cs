using System;

namespace OticaSaas.Domain.Entities;

public class ConsignmentEvent : AuditableEntity
{
    public Guid ConsignmentAgreementId { get; set; }
    public string EventType { get; set; } = string.Empty; // CREATED, ACTIVATED, SHIPPED, RECEIVED, SOLD, RETURNED, SETTLED, CANCELLED
    public string Description { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string? MetadataJson { get; set; }

    public ConsignmentAgreement ConsignmentAgreement { get; set; } = null!;
}
