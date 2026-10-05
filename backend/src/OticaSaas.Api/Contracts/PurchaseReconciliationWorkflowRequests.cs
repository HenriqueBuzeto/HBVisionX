using System;

namespace OticaSaas.Api.Contracts
{
    public sealed record AttachReceiptRequest(
        Guid PurchaseReceiptId,
        long Version);

    public sealed record RefreshPhysicalSnapshotRequest(
        long Version);

    public sealed record RecalculateDivergencesRequest(
        long Version);

    public sealed record ResolveReconciliationDivergenceRequest(
        long Version,
        string ResolutionType,
        string Reason);

    public sealed record OverrideReconciliationDivergenceRequest(
        long Version,
        string Reason,
        string Justification,
        bool ConfirmRiskAcceptance);

    public sealed record SubmitPurchaseReconciliationRequest(
        long Version);
}
