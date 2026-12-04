namespace OticaSaas.Domain.Constants;

public static class StockTransferConstants
{
    // Classificações Jurídicas Oficiais
    public const string ClassificationInternalWarehouse = "INTERNAL_WAREHOUSE_MOVE";
    public const string ClassificationSameOwnerTransfer = "SAME_OWNER_BRANCH_TRANSFER";
    public const string ClassificationIntercompanySaleRequired = "INTERCOMPANY_SALE_REQUIRED";
    public const string ClassificationThirdPartyRequired = "THIRD_PARTY_OPERATION_REQUIRED";
    public const string ClassificationUnclassifiedBlocked = "UNCLASSIFIED_BLOCKED";

    // Estados Logísticos Operacionais
    public const string StatusDraft = "DRAFT";
    public const string StatusRequested = "REQUESTED";
    public const string StatusApproved = "APPROVED";
    public const string StatusPicking = "PICKING";
    public const string StatusReadyToDispatch = "READY_TO_DISPATCH";
    public const string StatusDispatched = "DISPATCHED";
    public const string StatusInTransit = "IN_TRANSIT";
    public const string StatusPartiallyReceived = "PARTIALLY_RECEIVED";
    public const string StatusReceiving = "RECEIVING";
    public const string StatusCompleted = "COMPLETED";
    public const string StatusRejected = "REJECTED";
    public const string StatusCancelled = "CANCELLED";
    public const string StatusReceiptDiscrepancy = "RECEIPT_DISCREPANCY";
    public const string StatusException = "EXCEPTION";

    // Estados Fiscais
    public const string FiscalStatusNotRequired = "NOT_REQUIRED";
    public const string FiscalStatusAwaitingClassification = "AWAITING_CLASSIFICATION";
    public const string FiscalStatusAwaitingIssue = "AWAITING_ISSUE";
    public const string FiscalStatusAwaitingAuthorization = "AWAITING_AUTHORIZATION";
    public const string FiscalStatusAuthorized = "AUTHORIZED";
    public const string FiscalStatusRejected = "REJECTED";
    public const string FiscalStatusCancelled = "CANCELLED";
    public const string FiscalStatusPendingAdjustment = "PENDING_ADJUSTMENT";

    // Tipos de Divergência de Recebimento
    public const string DiscrepancyShortage = "SHORTAGE"; // Falta
    public const string DiscrepancyExcess = "EXCESS";     // Sobra
    public const string DiscrepancyDamaged = "DAMAGED";   // Avaria / Quebra
}
