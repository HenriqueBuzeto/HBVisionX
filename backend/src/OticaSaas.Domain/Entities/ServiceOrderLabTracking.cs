using System;

namespace OticaSaas.Domain.Entities;

public class ServiceOrderLabTracking
{
    public Guid? LabSupplierId { get; private set; }
    public string? ExternalOrderNumber { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }
    public DateTimeOffset? ExpectedAt { get; private set; }
    public DateTimeOffset? ReturnedAt { get; private set; }
    
    public Supplier? LabSupplier { get; private set; }

    protected ServiceOrderLabTracking() { }

    public ServiceOrderLabTracking(
        Guid? labSupplierId,
        string? externalOrderNumber,
        DateTimeOffset? sentAt,
        DateTimeOffset? expectedAt,
        DateTimeOffset? returnedAt)
    {
        Update(labSupplierId, externalOrderNumber, sentAt, expectedAt, returnedAt);
    }

    public void Update(
        Guid? labSupplierId,
        string? externalOrderNumber,
        DateTimeOffset? sentAt,
        DateTimeOffset? expectedAt,
        DateTimeOffset? returnedAt)
    {
        if (returnedAt.HasValue && sentAt.HasValue && returnedAt.Value < sentAt.Value)
            throw new ArgumentException("ReturnedAt cannot be earlier than SentAt");
            
        if (expectedAt.HasValue && sentAt.HasValue && expectedAt.Value < sentAt.Value)
            throw new ArgumentException("ExpectedAt cannot be earlier than SentAt");

        LabSupplierId = labSupplierId;
        ExternalOrderNumber = externalOrderNumber;
        SentAt = sentAt;
        ExpectedAt = expectedAt;
        ReturnedAt = returnedAt;
    }
}
