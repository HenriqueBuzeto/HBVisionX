namespace OticaSaas.Domain.Entities;

public enum PurchaseReceiptStatus
{
    Draft,
    AwaitingManualApproval,
    InConference,
    AwaitingOverReceiptApproval,
    ReadyToPost,
    Posted,
    Canceled,
    Reversed
}
