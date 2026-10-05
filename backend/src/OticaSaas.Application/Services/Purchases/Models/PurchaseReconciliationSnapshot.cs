using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Services.Purchases.Models
{
    public sealed record PurchaseReconciliationSnapshot(
        Guid ReconciliationId,
        long SourceVersion,
        Guid TenantId,
        Guid BranchId,
        Guid SupplierInvoiceId,
        IReadOnlyList<PurchaseReconciliationItemSnapshot> Items,
        PurchaseReconciliationToleranceSnapshot Tolerances);

    public sealed record PurchaseReconciliationItemSnapshot(
        Guid ReconciliationItemId,
        Guid? PurchaseOrderItemId,
        Guid SupplierInvoiceItemId,
        Guid? ProductId,
        Guid? ProductVariantId,
        string OrderedUnit,
        string InvoicedUnit,
        string StockUnit,
        decimal ConversionFactor,
        decimal OrderedQuantity,
        decimal InvoicedQuantity,
        decimal ReceivedQuantity,
        decimal AcceptedQuantity,
        decimal QuarantineQuantity,
        decimal RejectedQuantity,
        decimal OrderedUnitPrice,
        decimal InvoicedUnitPrice,
        decimal? RecognizedUnitPrice);

    public sealed record PurchaseReconciliationToleranceSnapshot(
        decimal QuantityAbsoluteTolerance,
        decimal QuantityPercentageTolerance,
        decimal PriceAbsoluteTolerance,
        decimal PricePercentageTolerance);

    public sealed record ReconciliationDivergenceResult(
        long SourceVersion,
        string DetectionHash,
        IReadOnlyList<DetectedReconciliationDivergence> Divergences);

    public sealed record DetectedReconciliationDivergence(
        Guid? ReconciliationItemId,
        string Code,
        string Category,
        string Severity,
        decimal? ExpectedValue,
        decimal? ActualValue,
        decimal? AbsoluteDifference,
        decimal? PercentageDifference,
        bool BlocksApproval,
        IReadOnlyDictionary<string, object?> Metadata);

    public sealed record ReconciliationDivergenceSummary(
        int InfoCount,
        int WarningCount,
        int CriticalCount,
        bool HasBlockingDivergences);

    public sealed record GetOrCreateReconciliationResult(
        Guid ReconciliationId,
        string Number,
        string Status,
        int Version,
        bool WasCreated,
        bool WasReceiptLinked
    );

    public sealed record ResolveDivergenceResult(bool Success, string Message, long NewVersion);
    public sealed record OverrideDivergenceResult(bool Success, string Message, long NewVersion);
    public sealed record SubmitForApprovalResult(bool Success, string Message, long NewVersion, string NewStatus);
}
