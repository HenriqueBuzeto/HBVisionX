using System;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Domain.Entities;

public class ServiceOrderEventLog : BaseEntity
{
    public Guid OpticalServiceOrderId { get; private set; }
    
    public string EventType { get; private set; } = string.Empty;
    public ServiceOrderStatus FromStatus { get; private set; }
    public ServiceOrderStatus ToStatus { get; private set; }
    
    public DateTimeOffset OccurredAt { get; private set; }
    
    public Guid UserId { get; private set; }
    
    public string Reason { get; private set; } = string.Empty;
    
    public string? MetadataJson { get; private set; }

    protected ServiceOrderEventLog() { }

    public ServiceOrderEventLog(
        Guid opticalServiceOrderId,
        ServiceOrderStatus fromStatus,
        ServiceOrderStatus toStatus,
        Guid userId,
        string reason,
        string? metadataJson = null,
        DateTimeOffset? occurredAt = null)
        : this(opticalServiceOrderId, toStatus.ToString(), fromStatus, toStatus, userId, reason, metadataJson, occurredAt)
    {
    }

    public ServiceOrderEventLog(
        Guid opticalServiceOrderId,
        string eventType,
        ServiceOrderStatus fromStatus,
        ServiceOrderStatus toStatus,
        Guid userId,
        string reason,
        string? metadataJson = null,
        DateTimeOffset? occurredAt = null)
    {
        OpticalServiceOrderId = opticalServiceOrderId;
        EventType = string.IsNullOrWhiteSpace(eventType) ? toStatus.ToString() : eventType;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        OccurredAt = occurredAt ?? DateTimeOffset.UtcNow;
        UserId = userId;
        Reason = reason ?? string.Empty;
        MetadataJson = metadataJson;
    }
}
