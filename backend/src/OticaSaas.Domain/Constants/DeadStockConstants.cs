namespace OticaSaas.Domain.Constants;

public static class DeadStockConstants
{
    // Faixas de Dias sem Venda / Antiguidade
    public const string AgeRangeUpTo30 = "UP_TO_30";
    public const string AgeRange31To60 = "31_TO_60";
    public const string AgeRange61To90 = "61_TO_90";
    public const string AgeRange91To180 = "91_TO_180";
    public const string AgeRangeOver180 = "OVER_180";
    public const string AgeRangeCustom = "CUSTOM";

    // Classificação de Situação de Giro
    public const string SituationNeverSold = "NEVER_SOLD";             // Produto nunca vendido
    public const string SituationNoSales = "NO_SALES";                 // Sem venda há >= 90 dias
    public const string SituationSlowMoving = "SLOW_MOVING";           // Baixa rotatividade (31 a 89 dias)
    public const string SituationDeadStock = "DEAD_STOCK";             // Estoque encalhado / antigo (> 180 dias)
    public const string SituationExcessCoverage = "EXCESS_COVERAGE";   // Excesso de cobertura comparado à reposição
    public const string SituationRecentNoHistory = "RECENT_NO_HISTORY";// Produto recém-recebido (< 30 dias) sem vendas ainda
    public const string SituationActive = "ACTIVE";                    // Giro normal

    // Ações de Redistribuição
    public const string ActionTransferSuggested = "TRANSFER_SUGGESTED";
    public const string ActionClearancePromotion = "CLEARANCE_PROMOTION";
    public const string ActionReturnToSupplier = "RETURN_TO_SUPPLIER";
    public const string ActionNone = "NONE";

    // Permissões
    public const string PermissionView = "stock.deadstock.view";
    public const string PermissionViewCosts = "stock.deadstock.viewcosts";
    public const string PermissionRedistribute = "stock.deadstock.redistribute";
}
