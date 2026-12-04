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

    // Fase 2: Condicional Óptica
    public const string ConditionalOut = "CONDITIONAL_OUT";
    public const string ConditionalReturn = "CONDITIONAL_RETURN";
    public const string ConditionalSale = "CONDITIONAL_SALE";

    // Fase 2: Consignação Mercantil
    public const string ConsignmentReceipt = "CONSIGNMENT_RECEIPT";
    public const string ConsignmentReturn = "CONSIGNMENT_RETURN";
    public const string ConsignmentShipment = "CONSIGNMENT_SHIPMENT";
    public const string ConsignmentShipmentReturn = "CONSIGNMENT_SHIPMENT_RETURN";
    public const string ConsignmentSale = "CONSIGNMENT_SALE";
    
    // Gate 08: Laboratório & Refações de OS
    public const string RemakeOut = "REMAKE_OUT";
    public const string RemakeReturn = "REMAKE_RETURN";
}
