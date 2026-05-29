namespace OticaSaas.Api.Contracts.Dashboard;

public sealed class FinancialSummaryResponse
{
    public FinancialKpisResponse Kpis { get; set; } = new();
    public List<DashboardChartPointDto> CashFlow { get; set; } = new();
    public List<DashboardChartPointDto> IncomeVsExpense { get; set; } = new();
    public List<object> Receivables { get; set; } = new();
    public List<object> Payables { get; set; } = new();
}

public sealed class FinancialKpisResponse
{
    public decimal CashOnHand { get; set; }
    public decimal ProjectedBalance { get; set; }
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
    public decimal OverdueReceivables { get; set; }
    public decimal OverduePayables { get; set; }
}
