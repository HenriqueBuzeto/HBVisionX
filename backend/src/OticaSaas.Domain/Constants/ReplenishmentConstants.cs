namespace OticaSaas.Domain.Constants;

public static class ReplenishmentConstants
{
    // Métodos de Reposição
    public const string MethodManual = "MANUAL";
    public const string MethodMinMax = "MIN_MAX";
    public const string MethodReorderPoint = "REORDER_POINT";
    public const string MethodOnDemand = "ON_DEMAND";

    // Status de Estoque
    public const string StockStatusNormal = "NORMAL";
    public const string StockStatusBelowMinimum = "BELOW_MINIMUM";
    public const string StockStatusStockout = "STOCKOUT"; // Ruptura
    public const string StockStatusExcess = "EXCESS";
    public const string StockStatusNoPolicy = "NO_POLICY";

    // Tipo de Sugestão de Reposição
    public const string SuggestionTypeBuy = "BUY";
    public const string SuggestionTypeTransfer = "TRANSFER";
    public const string SuggestionTypeNone = "NONE";

    // Status da Decisão de Reposição
    public const string DecisionStatusPending = "PENDING";
    public const string DecisionStatusApproved = "APPROVED";
    public const string DecisionStatusRejected = "REJECTED";
    public const string DecisionStatusIgnored = "IGNORED";

    // Permissões de Reposição
    public const string PermissionView = "stock.replenishment.view";
    public const string PermissionConfigure = "stock.replenishment.configure";
    public const string PermissionApprove = "stock.replenishment.approve";
}
