namespace OticaSaas.Domain.Constants;

public static class StockMovementTypes
{
    public const string PurchaseReceipt = "PURCHASE_RECEIPT";
    public const string PurchaseReceiptReversal = "PURCHASE_RECEIPT_REVERSAL";
    public const string Sale = "SALE";
    public const string SaleCancel = "SALE_CANCEL";
    public const string ManualAdjustmentIn = "MANUAL_ADJUSTMENT_IN";
    public const string ManualAdjustmentOut = "MANUAL_ADJUSTMENT_OUT";
    public const string Reservation = "RESERVATION";
    public const string ReservationRelease = "RESERVATION_RELEASE";
    public const string Block = "BLOCK";
    public const string Unblock = "UNBLOCK";
    public const string Quarantine = "QUARANTINE";
    public const string QuarantineRelease = "QUARANTINE_RELEASE";
    public const string InventoryGain = "INVENTORY_GAIN";
    public const string InventoryLoss = "INVENTORY_LOSS";
    public const string TransferOut = "TRANSFER_OUT";
    public const string TransferIn = "TRANSFER_IN";
    public const string TransferReversal = "TRANSFER_REVERSAL";
}
