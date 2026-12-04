using System;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Domain.Entities;

public class ServiceOrderRemake : BaseEntity
{
    public Guid OpticalServiceOrderId { get; private set; }
    public int Sequence { get; private set; }
    public Guid InspectionId { get; private set; }
    
    public string ReasonCode { get; private set; }
    public RemakeResponsibleParty ResponsibleParty { get; private set; }
    
    public Guid? LabSupplierId { get; private set; }
    
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset CreatedAt => StartedAt;
    public DateTimeOffset? ReturnedAt { get; private set; }
    
    public decimal AdditionalCost { get; private set; }
    public string CostAssignedTo { get; private set; } = string.Empty;
    public string Notes { get; private set; } = string.Empty;

    protected ServiceOrderRemake() 
    {
        ReasonCode = string.Empty;
    }

    public ServiceOrderRemake(
        Guid opticalServiceOrderId,
        int sequence,
        Guid inspectionId,
        string reasonCode,
        RemakeResponsibleParty responsibleParty,
        decimal additionalCost,
        string costAssignedTo,
        Guid? labSupplierId = null,
        string? notes = null,
        Guid? remakeId = null)
    {
        if (string.IsNullOrWhiteSpace(reasonCode)) throw new ArgumentException("ReasonCode is required");
        if (additionalCost < 0) throw new ArgumentException("AdditionalCost cannot be negative");

        if (remakeId.HasValue && remakeId.Value != Guid.Empty)
        {
            Id = remakeId.Value;
        }

        OpticalServiceOrderId = opticalServiceOrderId;
        Sequence = sequence;
        InspectionId = inspectionId;
        ReasonCode = reasonCode;
        ResponsibleParty = responsibleParty;
        StartedAt = DateTimeOffset.UtcNow;
        CostAssignedTo = costAssignedTo ?? string.Empty;
        LabSupplierId = labSupplierId;
        AdditionalCost = additionalCost;
        Notes = notes ?? string.Empty;
    }
}
