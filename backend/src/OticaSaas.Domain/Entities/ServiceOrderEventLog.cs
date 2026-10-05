using System;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Domain.Entities;

public class ServiceOrderEventLog : BaseEntity
{
    public Guid OpticalServiceOrderId { get; private set; }
    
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
    {
        OpticalServiceOrderId = opticalServiceOrderId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        OccurredAt = occurredAt ?? DateTimeOffset.UtcNow;
        UserId = userId;
        Reason = reason ?? string.Empty;
        MetadataJson = metadataJson;
    }
}
