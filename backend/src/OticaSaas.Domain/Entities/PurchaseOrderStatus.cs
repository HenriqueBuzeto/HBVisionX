namespace OticaSaas.Domain.Entities;

public enum PurchaseOrderStatus
{
    Draft,
    PendingApproval,
    ReturnedForCorrection,
    Approved,
    Rejected,
    SentToSupplier,
    SupplierConfirmed,
    PartiallyReceived,
    FullyReceived,
    ClosedWithPendingBalance,
    ClosedWithDivergence,
    Completed,
    Canceled
}
