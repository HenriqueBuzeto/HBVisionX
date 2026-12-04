using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Domain.Services.OS;

namespace OticaSaas.Domain.Entities;

public class OpticalServiceOrder : AuditableEntity
{
    public Guid BranchId { get; private set; }
    
    public string OrderNumber { get; private set; }
    
    public Guid CustomerId { get; private set; }
    public Customer? Customer { get; private set; }

    public Guid SellerProfileId { get; private set; }
    public SellerProfile? SellerProfile { get; private set; }
    
    public Guid? QuoteId { get; private set; }
    public Quote? Quote { get; private set; }

    public Guid? OriginDraftId { get; private set; }
    
    public Guid? SaleId { get; private set; }
    public Sale? Sale { get; private set; }

    public decimal GrossAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal NetAmount { get; private set; }

    public Guid? AgreementId { get; private set; }
    public string? AgreementNameSnapshot { get; private set; }
    public string? AgreementRuleSnapshot { get; private set; }
    public Guid? PricingDecisionSnapshotId { get; private set; }

    public int CommercialSnapshotVersion { get; private set; } = 1;
    public DateTimeOffset? CommercialFrozenAt { get; private set; }

    public ICollection<ServiceOrderItem> Items { get; private set; } = new List<ServiceOrderItem>();

    public void UpdateCustomer(Guid customerId) { CustomerId = customerId; Version++; }
    public void UpdateSellerProfile(Guid sellerId) { SellerProfileId = sellerId; Version++; }
    public void UpdateExpectedDeliveryAt(DateTimeOffset? expectedDeliveryAt) { ExpectedDeliveryAt = expectedDeliveryAt; Version++; }

    public void SetOriginDraft(Guid draftId) { OriginDraftId = draftId; }

    public void UpdateCommercialSnapshot(
        decimal grossAmount,
        decimal discountAmount,
        decimal netAmount,
        Guid? agreementId = null,
        string? agreementNameSnapshot = null,
        string? agreementRuleSnapshot = null,
        Guid? pricingDecisionSnapshotId = null)
    {
        if (CommercialFrozenAt.HasValue)
        {
            throw new InvalidOperationException($"Não é possível alterar as condições comerciais de uma OS congelada em {CommercialFrozenAt.Value}.");
        }

        GrossAmount = grossAmount;
        DiscountAmount = discountAmount;
        NetAmount = netAmount;
        AgreementId = agreementId;
        AgreementNameSnapshot = agreementNameSnapshot;
        AgreementRuleSnapshot = agreementRuleSnapshot;
        PricingDecisionSnapshotId = pricingDecisionSnapshotId;
        CommercialSnapshotVersion++;
        Version++;
    }

    public void FreezeCommercial(DateTimeOffset frozenAt)
    {
        CommercialFrozenAt = frozenAt;
        Version++;
    }

    public void LinkSale(Guid saleId)
    {
        if (SaleId.HasValue && SaleId.Value != saleId)
        {
            throw new InvalidOperationException($"A OS #{OrderNumber} já está vinculada à venda '{SaleId.Value}' e não pode ser faturada novamente.");
        }
        SaleId = saleId;
        Version++;
    }

    
    public void UpdatePrescription(OpticalPrescriptionSnapshot prescription)
    {
        if (Status != ServiceOrderStatus.DRAFT && Status != ServiceOrderStatus.AWAITING_FRAME)
        {
            throw new InvalidOperationException($"Não é possível alterar a prescrição óptica quando a OS está em status '{Status}'. O contrato exige reabertura ou refazimento.");
        }
        PrescriptionSnapshot = prescription ?? throw new ArgumentNullException(nameof(prescription));
        Version++;
    }
    
    public void UpdateMeasurements(ServiceOrderMeasurements measurements)
    {
        if (Status != ServiceOrderStatus.DRAFT && Status != ServiceOrderStatus.AWAITING_FRAME)
        {
            throw new InvalidOperationException($"Não é possível alterar as medidas optics quando a OS está em status '{Status}'.");
        }
        Measurements = measurements ?? throw new ArgumentNullException(nameof(measurements));
        Version++;
    }

    public void UpdateFrame(ServiceOrderFrame frame)
    {
        if (Status != ServiceOrderStatus.DRAFT && Status != ServiceOrderStatus.AWAITING_FRAME && Status != ServiceOrderStatus.REMAKE)
        {
            throw new InvalidOperationException($"Não é possível alterar a armação quando a OS está em status '{Status}'.");
        }
        Frame = frame ?? throw new ArgumentNullException(nameof(frame));
        Version++;
    }

    public void AddEventLog(ServiceOrderStatus fromStatus, ServiceOrderStatus toStatus, Guid userId, string reason, string? metadataJson = null)
    {
        EventLogs.Add(new ServiceOrderEventLog(Id, toStatus.ToString(), fromStatus, toStatus, userId, reason, metadataJson));
    }

    public void AddEventLog(string eventType, ServiceOrderStatus fromStatus, ServiceOrderStatus toStatus, Guid userId, string reason, string? metadataJson = null)
    {
        EventLogs.Add(new ServiceOrderEventLog(Id, eventType, fromStatus, toStatus, userId, reason, metadataJson));
    }

    public ServiceOrderRemake AddRemake(int sequence, Guid inspectionId, string reason, RemakeResponsibleParty responsibleParty, decimal cost, string costAssignedTo, Guid? labSupplierId, string notes, Guid? remakeId = null)
    {
        var remake = new ServiceOrderRemake(Id, sequence, inspectionId, reason, responsibleParty, cost, costAssignedTo, labSupplierId, notes, remakeId);
        Remakes.Add(remake);
        return remake;
    }

    public void IncrementVersion() { Version++; }
    
    public ServiceOrderStatus Status { get; private set; }
    
    public ServiceOrderStatus? HoldPreviousStatus { get; private set; }
    
    public DateTimeOffset? ExpectedDeliveryAt { get; private set; } // Optional in DRAFT
    public DateTimeOffset? DeliveredAt { get; private set; }
    public long Version { get; private set; }

    public OpticalPrescriptionSnapshot PrescriptionSnapshot { get; private set; }
    public ServiceOrderMeasurements Measurements { get; private set; }
    public ServiceOrderFrame Frame { get; private set; }
    public ServiceOrderLabTracking LabTracking { get; private set; }

    public ICollection<ServiceOrderLensSpecification> Lenses { get; private set; } = new List<ServiceOrderLensSpecification>();
    public ICollection<ServiceOrderInspection> Inspections { get; private set; } = new List<ServiceOrderInspection>();
    public ICollection<ServiceOrderRemake> Remakes { get; private set; } = new List<ServiceOrderRemake>();
    public ICollection<ServiceOrderEventLog> EventLogs { get; private set; } = new List<ServiceOrderEventLog>();

    protected OpticalServiceOrder() 
    {
        OrderNumber = string.Empty;
        PrescriptionSnapshot = null!;
        Measurements = null!;
        Frame = null!;
        LabTracking = null!;
    }

    public OpticalServiceOrder(
        Guid tenantId,
        Guid branchId,
        string orderNumber,
        Guid customerId,
        Guid sellerProfileId,
        DateTimeOffset? expectedDeliveryAt,
        OpticalPrescriptionSnapshot prescriptionSnapshot,
        ServiceOrderMeasurements measurements,
        ServiceOrderFrame frame,
        ServiceOrderLabTracking labTracking,
        Guid? quoteId = null,
        Guid? saleId = null)
    {
        TenantId = tenantId;
        BranchId = branchId;
        OrderNumber = orderNumber ?? throw new ArgumentNullException(nameof(orderNumber));
        CustomerId = customerId;
        SellerProfileId = sellerProfileId;
        ExpectedDeliveryAt = expectedDeliveryAt;
        
        PrescriptionSnapshot = prescriptionSnapshot ?? throw new ArgumentNullException(nameof(prescriptionSnapshot));
        Measurements = measurements ?? throw new ArgumentNullException(nameof(measurements));
        Frame = frame ?? throw new ArgumentNullException(nameof(frame));
        LabTracking = labTracking ?? throw new ArgumentNullException(nameof(labTracking));
        
        QuoteId = quoteId;
        SaleId = saleId;
        
        Status = ServiceOrderStatus.DRAFT;
        Version = 1; // OCC initial version
    }

    public void TransitionTo(ServiceOrderStatus newStatus, IOpticalServiceOrderTransitionPolicy policy)
    {
        if (policy == null) throw new ArgumentNullException(nameof(policy));
        
        if (Status == newStatus) return; // Idempotent

        if (!policy.CanTransition(Status, newStatus))
            throw new InvalidOperationException($"Cannot transition from {Status} to {newStatus}");

        if (newStatus == ServiceOrderStatus.ON_HOLD)
        {
            HoldPreviousStatus = Status;
        }
        else if (Status == ServiceOrderStatus.ON_HOLD)
        {
            if (newStatus != HoldPreviousStatus && newStatus != ServiceOrderStatus.CANCELED)
                throw new InvalidOperationException($"Cannot transition from ON_HOLD to {newStatus}. Must return to {HoldPreviousStatus} or CANCELED.");
            
            HoldPreviousStatus = null;
        }

        Status = newStatus;
        Version++;
    }

    public bool IsTerminalStatus()
    {
        return Status == ServiceOrderStatus.DELIVERED || Status == ServiceOrderStatus.CANCELED;
    }

    public bool IsOverdue(DateTimeOffset now)
    {
        return ExpectedDeliveryAt.HasValue && ExpectedDeliveryAt.Value < now && !IsTerminalStatus();
    }

    public bool HasOpenIssue()
    {
        return Status == ServiceOrderStatus.ON_HOLD;
    }
}
