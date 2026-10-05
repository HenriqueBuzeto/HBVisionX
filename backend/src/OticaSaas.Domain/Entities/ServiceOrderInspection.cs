using System;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Domain.Entities;

public class ServiceOrderInspection : BaseEntity
{
    public Guid OpticalServiceOrderId { get; private set; }
    public DateTimeOffset InspectedAt { get; private set; }
    public Guid InspectedByUserId { get; private set; }
    
    public int AttemptNumber { get; private set; }
    public InspectionOutcome Outcome { get; private set; }
    
    // Dados Essenciais Estruturados
    public InspectedEyeValues? RightEye { get; private set; }
    public InspectedEyeValues? LeftEye { get; private set; }
    
    public decimal? RightDnp { get; private set; }
    public decimal? LeftDnp { get; private set; }
    public decimal? RightHeight { get; private set; }
    public decimal? LeftHeight { get; private set; }

    // Checklist visual extensível
    public string? ChecklistJson { get; private set; }
    public string? Notes { get; private set; }

    protected ServiceOrderInspection() { }

    public ServiceOrderInspection(
        Guid opticalServiceOrderId,
        DateTimeOffset inspectedAt,
        Guid inspectedByUserId,
        int attemptNumber,
        InspectionOutcome outcome,
        InspectedEyeValues? rightEye = null,
        InspectedEyeValues? leftEye = null,
        decimal? rightDnp = null,
        decimal? leftDnp = null,
        decimal? rightHeight = null,
        decimal? leftHeight = null,
        string? checklistJson = null,
        string? notes = null)
    {
        if (attemptNumber <= 0) throw new ArgumentException("AttemptNumber must be greater than zero");

        OpticalServiceOrderId = opticalServiceOrderId;
        InspectedAt = inspectedAt;
        InspectedByUserId = inspectedByUserId;
        AttemptNumber = attemptNumber;
        Outcome = outcome;
        
        RightEye = rightEye;
        LeftEye = leftEye;
        
        RightDnp = rightDnp;
        LeftDnp = leftDnp;
        RightHeight = rightHeight;
        LeftHeight = leftHeight;
        
        ChecklistJson = checklistJson;
        Notes = notes;
    }
}
