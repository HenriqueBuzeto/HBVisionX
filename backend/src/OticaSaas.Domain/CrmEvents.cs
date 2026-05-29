namespace OticaSaas.Domain;

public static class CrmEvents
{
    // Sales events
    public const string SALE_COMPLETED = "SALE_COMPLETED";
    public const string GLASSES_DELIVERED = "GLASSES_DELIVERED";
    public const string SALE_CANCELLED = "SALE_CANCELLED";
    public const string SALE_REFUNDED = "SALE_REFUNDED";

    // Recipe events
    public const string RECIPE_EXPIRING = "RECIPE_EXPIRING";
    public const string RECIPE_EXPIRED = "RECIPE_EXPIRED";
    public const string RECIPE_CREATED = "RECIPE_CREATED";

    // Customer events
    public const string CUSTOMER_BIRTHDAY = "CUSTOMER_BIRTHDAY";
    public const string CUSTOMER_INACTIVE = "CUSTOMER_INACTIVE";
    public const string CUSTOMER_CREATED = "CUSTOMER_CREATED";
    public const string CUSTOMER_UPDATED = "CUSTOMER_UPDATED";

    // NPS events
    public const string NPS_NEGATIVE = "NPS_NEGATIVE";
    public const string NPS_NEUTRAL = "NPS_NEUTRAL";
    public const string NPS_POSITIVE = "NPS_POSITIVE";

    // Purchase events
    public const string NO_PURCHASE_180_DAYS = "NO_PURCHASE_180_DAYS";
    public const string NO_PURCHASE_365_DAYS = "NO_PURCHASE_365_DAYS";
    public const string FIRST_PURCHASE = "FIRST_PURCHASE";

    // Product events
    public const string PRODUCT_OUT_OF_STOCK = "PRODUCT_OUT_OF_STOCK";
    public const string PRODUCT_LOW_STOCK = "PRODUCT_LOW_STOCK";

    // Financial events
    public const string PAYMENT_OVERDUE = "PAYMENT_OVERDUE";
    public const string PAYMENT_RECEIVED = "PAYMENT_RECEIVED";

    // Subscription events
    public const string SUBSCRIPTION_RENEWAL_DUE = "SUBSCRIPTION_RENEWAL_DUE";
    public const string SUBSCRIPTION_EXPIRED = "SUBSCRIPTION_EXPIRED";
    public const string SUBSCRIPTION_UPGRADED = "SUBSCRIPTION_UPGRADED";
    public const string SUBSCRIPTION_DOWNGRADED = "SUBSCRIPTION_DOWNGRADED";
}
