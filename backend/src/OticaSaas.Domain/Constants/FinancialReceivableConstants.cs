namespace OticaSaas.Domain.Constants;

public static class FinancialReceivableStatus
{
    public const string Open = "open";
    public const string Paid = "paid";
    public const string Overdue = "overdue";
    public const string Canceled = "canceled";
}

public static class FinancialReceivableSource
{
    public const string Manual = "manual";
    public const string Sale = "sale";
    public const string Migration = "migration";
}
