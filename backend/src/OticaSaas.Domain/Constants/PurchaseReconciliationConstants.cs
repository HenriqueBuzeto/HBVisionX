namespace OticaSaas.Domain.Constants;

public static class DivergenceSeverity
{
    public const string Info = "INFO";
    public const string Warning = "WARNING";
    public const string Critical = "CRITICAL";
}

public static class DivergenceStatus
{
    public const string Open = "OPEN";
    public const string Resolved = "RESOLVED";
    public const string Overridden = "OVERRIDDEN";
    public const string Invalidated = "INVALIDATED";
}

public static class DivergenceCategory
{
    public const string Quantity = "QUANTITY";
    public const string Price = "PRICE";
    public const string Tax = "TAX";
    public const string Product = "PRODUCT";
}

public static class DivergenceCode
{
    public const string OrderItemMissingInInvoice = "ORDER_ITEM_MISSING_IN_INVOICE";
    public const string UnexpectedInvoiceItem = "UNEXPECTED_INVOICE_ITEM";
    public const string InvoicedQuantityOverOrder = "INVOICED_QUANTITY_OVER_ORDER";
    public const string InvoicedQuantityUnderOrder = "INVOICED_QUANTITY_UNDER_ORDER";
    public const string ReceivedQuantityOverInvoice = "RECEIVED_QUANTITY_OVER_INVOICE";
    public const string ReceivedQuantityUnderInvoice = "RECEIVED_QUANTITY_UNDER_INVOICE";
    public const string AcceptedQuantityUnderReceived = "ACCEPTED_QUANTITY_UNDER_RECEIVED";
    public const string RejectedQuantity = "REJECTED_QUANTITY";
    public const string QuarantinedQuantity = "QUARANTINED_QUANTITY";
    public const string OrderInvoicePriceMismatch = "ORDER_INVOICE_PRICE_MISMATCH";
    public const string RecognizedPriceMismatch = "RECOGNIZED_PRICE_MISMATCH";
    public const string UnitMismatch = "UNIT_MISMATCH";
    public const string ConversionFactorMismatch = "CONVERSION_FACTOR_MISMATCH";
    public const string ProductMismatch = "PRODUCT_MISMATCH";
    public const string VariantMismatch = "VARIANT_MISMATCH";
    public const string DuplicateItem = "DUPLICATE_ITEM";
}
