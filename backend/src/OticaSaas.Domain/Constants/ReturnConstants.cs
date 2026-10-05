namespace OticaSaas.Domain.Constants;

public static class ReturnStatus
{
    public const string Draft = "DRAFT";
    public const string PendingApproval = "PENDING_APPROVAL";
    public const string Approved = "APPROVED";
    public const string Completed = "COMPLETED";
    public const string Canceled = "CANCELED";
}

public static class InventoryDisposition
{
    public const string Restock = "RESTOCK";
    public const string Quarantine = "QUARANTINE";
    public const string Blocked = "BLOCKED";
    public const string NoReturnToStock = "NO_RETURN_TO_STOCK";
}

public static class RefundStatus
{
    public const string RefundRequested = "REFUND_REQUESTED";
    public const string RefundPending = "REFUND_PENDING";
    public const string Refunded = "REFUNDED";
    public const string PartiallyRefunded = "PARTIALLY_REFUNDED";
    public const string NoRefund = "NO_REFUND";
}
