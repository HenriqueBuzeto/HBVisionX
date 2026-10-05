namespace OticaSaas.Domain.Constants;

public static class QuoteStatus
{
    public const string Draft = "draft";
    public const string Open = "open";
    public const string Accepted = "accepted";
    public const string Rejected = "rejected";
    public const string Expired = "expired";
    public const string Converted = "converted";
    public const string Canceled = "canceled";
}

public static class SalesOrderStatus
{
    public const string Draft = "draft";
    public const string Confirmed = "confirmed";
    public const string Expired = "expired";
    public const string Converted = "converted";
    public const string Canceled = "canceled";
}

public static class SalesReturnStatus
{
    public const string Requested = "requested";
    public const string InReview = "in_review";
    public const string Approved = "approved";
    public const string Rejected = "rejected";
    public const string Processing = "processing";
    public const string Completed = "completed";
    public const string Canceled = "canceled";
}

public static class ReturnInventoryDisposition
{
    public const string Restock = "restock";
    public const string Quarantine = "quarantine";
    public const string Damaged = "damaged";
    public const string NoPhysicalReturn = "no_physical_return";
}

public static class ReturnRefundStatus
{
    public const string NotRequired = "not_required";
    public const string Pending = "pending";
    public const string PartiallyRefunded = "partially_refunded";
    public const string Refunded = "refunded";
    public const string Failed = "failed";
}

public static class ReturnReason
{
    public const string Defect = "defect";
    public const string Warranty = "warranty";
    public const string CustomerRegret = "customer_regret";
    public const string WrongItem = "wrong_item";
    public const string SizeMismatch = "size_mismatch";
    public const string CommercialError = "commercial_error";
    public const string Other = "other";
}
