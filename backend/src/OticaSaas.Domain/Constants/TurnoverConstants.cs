namespace OticaSaas.Domain.Constants;

public static class TurnoverConstants
{
    // Critérios de Curva ABC
    public const string AbcByRevenue = "REVENUE";       // Faturamento / Venda Bruta
    public const string AbcByCogs = "COGS";             // CMV (Custo das Mercadorias Vendidas)
    public const string AbcByQuantity = "QUANTITY";     // Volume de Unidades Vendidas

    // Classes ABC
    public const string ClassA = "A"; // Padrão até 80% acumulado
    public const string ClassB = "B"; // Padrão 80% a 95% acumulado
    public const string ClassC = "C"; // Padrão > 95% acumulado
    public const string ClassNoSales = "SEM_GIRO"; // Sem vendas no período analisado

    // Períodos de Análise Padrão (Dias)
    public const int Period30Days = 30;
    public const int Period60Days = 60;
    public const int Period90Days = 90;
    public const int Period180Days = 180;
    public const int Period365Days = 365;

    // Métricas de Cobertura
    public const string CoverageAdequate = "ADEQUATE";     // 15 a 60 dias (cobertura equilibrada)
    public const string CoverageAttention = "ATTENTION";   // 61 a 90 dias (faixa intermediária de atenção)
    public const string CoverageLow = "LOW";               // < 15 dias (risco de ruptura iminente)
    public const string CoverageExcess = "EXCESS";         // > 90 dias (excesso de cobertura)
    public const string CoverageStockout = "STOCKOUT";     // Saldo elegível zero
    public const string CoverageNoDemand = "NO_DEMAND";     // Sem consumo no período

    // Permissões
    public const string PermissionView = "stock.turnover.view";
    public const string PermissionViewCosts = "stock.turnover.viewcosts";
    public const string PermissionExport = "stock.turnover.export";
}
