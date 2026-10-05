namespace OticaSaas.Domain.Constants;

public static class CommissionConstants
{
    public static class EntryStatus
    {
        public const string Pending = "PENDING";
        public const string Approved = "APPROVED";
        public const string PartiallyPaid = "PARTIALLY_PAID";
        public const string Paid = "PAID";
        public const string Canceled = "CANCELED";
        public const string Reversed = "REVERSED";
    }

    public static class AdjustmentType
    {
        public const string PartialReturn = "PARTIAL_RETURN";
        public const string FullReturn = "FULL_RETURN";
        public const string SaleCancellation = "SALE_CANCELLATION";
        public const string ManualCorrection = "MANUAL_CORRECTION";
    }

    public static class RuleType
    {
        public const string Default = "DEFAULT";
        public const string BySeller = "BY_SELLER";
        public const string ByProduct = "BY_PRODUCT";
        public const string ByCategory = "BY_CATEGORY";
        public const string ByBrand = "BY_BRAND";
    }
}
