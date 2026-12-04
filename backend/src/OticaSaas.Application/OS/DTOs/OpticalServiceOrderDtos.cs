using System;
using System.Collections.Generic;
using OticaSaas.Domain.Entities.Enums.OS;

namespace OticaSaas.Application.OS.DTOs;

public record CreateOpticalServiceOrderRequest(
    Guid CustomerId,
    Guid SellerProfileId,
    Guid? QuoteId,
    Guid? OriginDraftId,
    string? SourceDraftHash,
    Guid? SaleId,
    DateTimeOffset? ExpectedDeliveryAt,
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal NetAmount,
    Guid? AgreementId,
    string? AgreementNameSnapshot,
    string? AgreementRuleSnapshot,
    PrescriptionDto Prescription,
    MeasurementsDto Measurements,
    FrameDto Frame,
    List<LensDto> Lenses,
    List<CreateServiceOrderItemRequest>? Items
);

public record CreateServiceOrderItemRequest(
    ServiceOrderItemType ItemType,
    string DescriptionSnapshot,
    decimal Quantity,
    decimal GrossUnitPrice,
    decimal ItemDiscountAmount,
    decimal AllocatedOrderDiscountAmount,
    Guid? ProductId,
    Guid? VariantId,
    string? SkuSnapshot,
    string? BrandSnapshot,
    LensEye? EyeSide,
    Guid? AgreementId,
    decimal AgreementDiscountAmount,
    bool RequiresStockReservation
);

public record UpdateOpticalServiceOrderRequest(
    long Version,
    Guid CustomerId,
    Guid SellerProfileId,
    Guid? QuoteId,
    Guid? SaleId,
    DateTimeOffset? ExpectedDeliveryAt,
    PrescriptionDto Prescription,
    MeasurementsDto Measurements,
    FrameDto Frame,
    List<LensDto> Lenses
);

public record CustomerDto(Guid Id, string Name, string? Document);
public record SellerDto(Guid Id, string Name);
public record LabTrackingDto(Guid? LabSupplierId, string? ExternalOrderNumber, DateTimeOffset? ExpectedAt);
public record InspectionDto(Guid Id, int AttemptNumber, InspectionOutcome Outcome, string? Notes, DateTimeOffset InspectedAt);
public record RemakeDto(Guid Id, int Sequence, Guid InspectionId, string ReasonCode, RemakeResponsibleParty ResponsibleParty, string CostAssignedTo, decimal AdditionalCost, string Notes, DateTimeOffset CreatedAt);
public record EventLogDto(Guid Id, string EventType, ServiceOrderStatus FromStatus, ServiceOrderStatus ToStatus, DateTimeOffset OccurredAt, Guid UserId, string Reason, string? MetadataJson)
{
    public EventLogDto(Guid id, ServiceOrderStatus fromStatus, ServiceOrderStatus toStatus, DateTimeOffset occurredAt, Guid userId, string reason, string? metadataJson)
        : this(id, toStatus.ToString(), fromStatus, toStatus, occurredAt, userId, reason, metadataJson)
    {
    }
}

public record PrescriptionDto(
    DateOnly? PrescriptionDate,
    DateOnly? ExpiryDate,
    string? PrescriberName,
    string? PrescriberRegistration,
    string? Notes,
    Guid? SourcePrescriptionId,
    EyePrescriptionDto? RightEye,
    EyePrescriptionDto? LeftEye
);

public record EyePrescriptionDto(
    decimal Sphere,
    decimal Cylinder,
    int? Axis,
    decimal Addition,
    decimal? PrismHorizontal,
    PrismHorizontalBase? PrismHorizontalBase,
    decimal? PrismVertical,
    PrismVerticalBase? PrismVerticalBase
);

public record MeasurementsDto(
    decimal? DnpRight,
    decimal? DnpLeft,
    decimal? RightHeight,
    decimal? LeftHeight,
    decimal? BinocularPd,
    decimal? NearPd
);

public record FrameDto(
    FrameSource Source,
    Guid? ProductId,
    Guid? ProductVariantId,
    string? Brand,
    string? Model,
    string? Reference,
    string? Sku,
    string? Color,
    string? Material,
    string? Shape,
    decimal? MeasureA,
    decimal? MeasureB,
    decimal? Dbl,
    decimal? Ed,
    decimal? TempleLength
);

public record LensDto(
    LensEye Eye,
    Guid? ProductId,
    Guid? ProductVariantId,
    string? Manufacturer,
    string? Line,
    string? Design,
    string? VisionType,
    string? Material,
    string? RefractiveIndex,
    string? Treatment,
    bool Photochromic,
    string? PhotochromicTechnology,
    bool Polarized,
    string? Color,
    decimal? Diameter,
    string? Notes
);

public record TransitionRequest(long Version, string? Reason = null);
public record SendToLabRequest(long Version, Guid? LabSupplierId, string? ExternalOrderNumber);
public record HoldRequest(long Version, string Reason);
public record CancelRequest(long Version, string Reason);

public record AddInspectionRequest(
    long Version,
    InspectionOutcome Outcome,
    EyePrescriptionDto? RightEye,
    EyePrescriptionDto? LeftEye,
    string? Notes
);

public record RemakeMaterialItemRequest(
    Guid ProductId,
    Guid? ProductVariantId,
    decimal Quantity,
    string ItemType, // "LENS", "FRAME", "ACCESSORY"
    string MaterialSource // "STORE", "LAB", "CUSTOMER"
);

public record AddRemakeRequest(
    long Version,
    int Sequence,
    Guid? InspectionId,
    string ReasonCode,
    RemakeResponsibleParty ResponsibleParty,
    string? CostAssignedTo,
    Guid? LabSupplierId,
    decimal AdditionalCost,
    string? Notes,
    List<RemakeMaterialItemRequest>? MaterialsToConsume = null,
    string? NewFrameModel = null,
    string? NewFrameColor = null,
    string? NewFrameSize = null,
    string? NewFrameBrand = null
);

public record OpticalServiceOrderSummaryResponse(
    int TotalOpen,
    int Draft,
    int AwaitingFrame,
    int ReadyForLab,
    int SentToLab,
    int InProduction,
    int ReceivedFromLab,
    int InInspection,
    int ReadyForDelivery,
    int Overdue,
    int Delivered,
    int Canceled
);

public record ApiErrorResponse(
    string Code,
    string Message,
    object? Details = null
);

public record ServiceOrderItemDto(
    Guid Id,
    ServiceOrderItemType ItemType,
    string DescriptionSnapshot,
    string? SkuSnapshot,
    string? BrandSnapshot,
    LensEye? EyeSide,
    decimal Quantity,
    decimal GrossUnitPrice,
    decimal ItemDiscountAmount,
    decimal AllocatedOrderDiscountAmount,
    decimal NetUnitPrice,
    decimal NetLineTotal,
    Guid? AgreementId,
    decimal AgreementDiscountAmount,
    bool RequiresStockReservation,
    Guid? StockReservationId
);

public record ReadyForCheckoutResponse(
    Guid ServiceOrderId,
    string OrderNumber,
    Guid CustomerId,
    string CustomerName,
    string? Phone,
    Guid SellerId,
    string SellerName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpectedDeliveryAt,
    decimal NetAmount,
    string Status,
    bool HasSale,
    Guid? SaleId,
    int CommercialSnapshotVersion
);

public record CheckoutPreviewResponse(
    Guid ServiceOrderId,
    string OrderNumber,
    Guid CustomerId,
    string CustomerName,
    Guid SellerId,
    string SellerName,
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal NetAmount,
    Guid? AgreementId,
    string? AgreementNameSnapshot,
    string? AgreementRuleSnapshot,
    Guid? PricingDecisionSnapshotId,
    bool IsPricingStale,
    int CommercialSnapshotVersion,
    DateTimeOffset? CommercialFrozenAt,
    List<ServiceOrderItemDto> Items
);

public record OpticalServiceOrderDetailResponse(
    Guid Id,
    Guid BranchId,
    string OrderNumber,
    string Status,
    string OperationalGroup,
    bool IsOverdue,
    bool HasOpenIssue,
    CustomerDto Customer,
    SellerDto Seller,
    Guid? QuoteId,
    Guid? SaleId,
    Guid? OriginDraftId,
    decimal GrossAmount,
    decimal DiscountAmount,
    decimal NetAmount,
    Guid? AgreementId,
    string? AgreementNameSnapshot,
    int CommercialSnapshotVersion,
    DateTimeOffset? CommercialFrozenAt,
    PrescriptionDto Prescription,
    MeasurementsDto Measurements,
    FrameDto Frame,
    List<LensDto> Lenses,
    List<ServiceOrderItemDto> Items,
    LabTrackingDto? LabTracking,
    List<InspectionDto> Inspections,
    IReadOnlyList<RemakeDto> Remakes,
    IReadOnlyList<EventLogDto> Timeline,
    long Version,
    IReadOnlyList<string> AvailableActions
);

public record CheckoutOpticalServiceOrderRequest(
    long Version,
    int CommercialSnapshotVersion,
    Guid CashSessionId,
    List<CheckoutPaymentLineDto> PaymentLines
);

public record CheckoutPaymentLineDto(
    string Method,
    decimal Amount,
    string? Notes
);

public record CheckoutOpticalServiceOrderResponse(
    Guid SaleId,
    string SaleNumber,
    Guid ServiceOrderId,
    string OrderNumber,
    decimal TotalAmount,
    DateTimeOffset CheckoutCompletedAt,
    bool FiscalEnabled
);

