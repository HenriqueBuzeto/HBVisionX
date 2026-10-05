namespace OticaSaas.Domain.Constants;

public static class EconomicFoundationsConstants
{
    public static class CostStatus
    {
        public const string Final = "FINAL";
        public const string Unavailable = "UNAVAILABLE";
    }

    public static class CostSource
    {
        public const string InventoryWeightedAverage = "INVENTORY_WEIGHTED_AVERAGE";
        public const string Unavailable = "UNAVAILABLE";
    }

    public static class ValuationSource
    {
        public const string InventoryWeightedAverage = "INVENTORY_WEIGHTED_AVERAGE";
        public const string PurchaseReconciliation = "PURCHASE_RECONCILIATION";
        public const string Unavailable = "UNAVAILABLE";
    }
}
