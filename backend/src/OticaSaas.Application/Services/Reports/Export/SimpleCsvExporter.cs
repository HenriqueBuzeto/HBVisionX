using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using OticaSaas.Application.Services.Reports.Dtos;

namespace OticaSaas.Application.Services.Reports.Export;

public static class SimpleCsvExporter
{
    private static readonly CultureInfo PtBrCulture = new CultureInfo("pt-BR");

    public static (byte[] Content, string FileHash, int RowCount) ExportAgingReceivables(
        IReadOnlyList<AgingReceivableItemDto> items,
        AgingReceivableSummaryDto summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Número;Descrição;Cliente;Vencimento;Emissão;Status;Valor Original (R$);Saldo Restante (R$);Atraso (Dias);Faixa Aging;Filial");
        
        foreach (var item in items)
        {
            sb.AppendLine(string.Format(PtBrCulture,
                "{0};\"{1}\";\"{2}\";{3:dd/MM/yyyy};{4:dd/MM/yyyy};{5};{6:F2};{7:F2};{8};{9};\"{10}\"",
                Escape(item.ReceivableNumber),
                Escape(item.Description),
                Escape(item.CustomerName),
                item.DueDate,
                item.IssueDate,
                item.Status,
                item.OriginalAmount,
                item.RemainingAmount,
                item.DaysOverdue,
                item.AgingBucket,
                Escape(item.BranchName)));
        }

        sb.AppendLine();
        sb.AppendLine(string.Format(PtBrCulture, "--- RESUMO GERAL ---;;;;;;;;;;"));
        sb.AppendLine(string.Format(PtBrCulture, "Total Contas;Total a Receber;Total Vencido;A Vencer (Current);1-30 Dias;31-60 Dias;61-90 Dias;90+ Dias;;;"));
        sb.AppendLine(string.Format(PtBrCulture,
            "{0};{1:F2};{2:F2};{3:F2};{4:F2};{5:F2};{6:F2};{7:F2};;;",
            summary.TotalRecords,
            summary.TotalReceivable,
            summary.TotalOverdue,
            summary.CurrentAmount,
            summary.Aging1To30,
            summary.Aging31To60,
            summary.Aging61To90,
            summary.Aging90Plus));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportAgingPayables(
        IReadOnlyList<AgingPayableItemDto> items,
        AgingPayableSummaryDto summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Número;Descrição;Fornecedor;Vencimento;Emissão;Status;Valor Original (R$);Saldo Restante (R$);Atraso (Dias);Faixa Aging;Filial");

        foreach (var item in items)
        {
            sb.AppendLine(string.Format(PtBrCulture,
                "{0};\"{1}\";\"{2}\";{3:dd/MM/yyyy};{4:dd/MM/yyyy};{5};{6:F2};{7:F2};{8};{9};\"{10}\"",
                Escape(item.PayableNumber),
                Escape(item.Description),
                Escape(item.SupplierName),
                item.DueDate,
                item.IssueDate,
                item.Status,
                item.OriginalAmount,
                item.RemainingAmount,
                item.DaysOverdue,
                item.AgingBucket,
                Escape(item.BranchName)));
        }

        sb.AppendLine();
        sb.AppendLine("--- RESUMO GERAL ---;;;;;;;;;;");
        sb.AppendLine("Total Contas;Total a Pagar;Total Vencido;A Vencer (Current);1-30 Dias;31-60 Dias;61-90 Dias;90+ Dias;;;");
        sb.AppendLine(string.Format(PtBrCulture,
            "{0};{1:F2};{2:F2};{3:F2};{4:F2};{5:F2};{6:F2};{7:F2};;;",
            summary.TotalRecords,
            summary.TotalPayable,
            summary.TotalOverdue,
            summary.CurrentAmount,
            summary.Aging1To30,
            summary.Aging31To60,
            summary.Aging61To90,
            summary.Aging90Plus));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportCashFlow(
        IReadOnlyList<CashFlowReportItemDto> items,
        CashFlowReportSummaryDto summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Data;Entradas/Recebimentos (R$);Saídas/Pagamentos (R$);Resultado do Dia (R$);Saldo Acumulado (R$)");

        foreach (var item in items)
        {
            sb.AppendLine(string.Format(PtBrCulture,
                "{0:dd/MM/yyyy};{1:F2};{2:F2};{3:F2};{4:F2}",
                item.Date,
                item.Inflows,
                item.Outflows,
                item.NetFlow,
                item.AccumulatedBalance));
        }

        sb.AppendLine();
        sb.AppendLine("--- RESUMO GERAL ---;;;;");
        sb.AppendLine("Dias Analisados;Total Entradas (R$);Total Saídas (R$);Fluxo Líquido (R$);Saldo Final Projetado (R$)");
        sb.AppendLine(string.Format(PtBrCulture,
            "{0};{1:F2};{2:F2};{3:F2};{4:F2}",
            summary.TotalDays,
            summary.TotalInflows,
            summary.TotalOutflows,
            summary.NetCashFlow,
            summary.FinalProjectedBalance));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportDre(
        IReadOnlyList<DreReportLineDto> items,
        DreReportSummaryDto summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Linha DRE;Código;Valor (R$);% Receita Bruta;É Totalizador");

        foreach (var item in items)
        {
            sb.AppendLine(string.Format(PtBrCulture,
                "\"{0}\";{1};{2:F2};{3:F2}%;{4}",
                Escape(item.LineName),
                item.Code,
                item.Amount,
                item.PercentageOfGrossRevenue,
                item.IsTotalizer ? "SIM" : "NÃO"));
        }

        sb.AppendLine();
        sb.AppendLine("--- SÍNTESE EXECUTIVA DRE ---;;;;");
        sb.AppendLine("Receita Bruta (R$);Receita Líquida (R$);Lucro Bruto (R$);EBITDA (R$);Lucro Líquido (R$);Margem Líquida (%)");
        sb.AppendLine(string.Format(PtBrCulture,
            "{0:F2};{1:F2};{2:F2};{3:F2};{4:F2};{5:F2}%",
            summary.GrossRevenue,
            summary.NetRevenue,
            summary.GrossProfit,
            summary.Ebitda,
            summary.NetProfit,
            summary.NetMarginPercentage));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportCommissions(
        IReadOnlyList<CommercialProductivityItemDto> items,
        CommercialProductivitySummaryDto summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Vendedor;Qtd. Vendas;Volume Total (R$);Ticket Médio (R$);Meta (R$);% Meta;Comissão (R$);Status;Filial");

        foreach (var item in items)
        {
            sb.AppendLine(string.Format(PtBrCulture,
                "\"{0}\";{1};{2:F2};{3:F2};{4:F2};{5:F2}%;{6:F2};{7};\"{8}\"",
                Escape(item.SellerName),
                item.TotalSalesCount,
                item.TotalSalesAmount,
                item.AverageTicket,
                item.SalesGoalAmount,
                item.GoalAchievementPercent,
                item.CommissionAmount,
                item.CommissionStatus,
                Escape(item.BranchName)));
        }

        sb.AppendLine();
        sb.AppendLine("--- RESUMO GERAL ---;;;;;;;;");
        sb.AppendLine("Total Vendas (R$);Total Comissões (R$);Ticket Médio Geral;Atingimento Geral Meta (%);;;;;");
        sb.AppendLine(string.Format(PtBrCulture,
            "{0:F2};{1:F2};{2:F2};{3:F2}%;;;;;",
            summary.TotalSalesAmount,
            summary.TotalCommissionAmount,
            summary.OverallAverageTicket,
            summary.OverallGoalAchievementPercent));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportProfitability(
        IReadOnlyList<ProfitabilityItemDto> items,
        ProfitabilitySummaryDto summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Venda;Data;Cliente;Produto;Categoria;Qtd;Preço Un. (R$);Receita Total (R$);CPV Histórico (R$);Margem Bruta (R$);Margem (%);Filial");

        foreach (var item in items)
        {
            sb.AppendLine(string.Format(PtBrCulture,
                "\"{0}\";{1:dd/MM/yyyy HH:mm};\"{2}\";\"{3}\";\"{4}\";{5};{6:F2};{7:F2};{8:F2};{9:F2};{10:F2}%;\"{11}\"",
                Escape(item.SaleNumber),
                item.SaleDate,
                Escape(item.CustomerName),
                Escape(item.ProductName),
                Escape(item.CategoryName),
                item.Quantity,
                item.UnitPrice,
                item.TotalRevenue,
                item.HistoricalCostCpv,
                item.GrossMarginAmount,
                item.GrossMarginPercent,
                Escape(item.BranchName)));
        }

        sb.AppendLine();
        sb.AppendLine("--- RESUMO GERAL ---;;;;;;;;;;;");
        sb.AppendLine("Receita Bruta Total;CPV Histórico Total;Margem Bruta Total (R$);Margem Bruta Geral (%);Qtd Itens Vendidos;;;;;;;");
        sb.AppendLine(string.Format(PtBrCulture,
            "{0:F2};{1:F2};{2:F2};{3:F2}%;{4};;;;;;;",
            summary.TotalGrossRevenue,
            summary.TotalCpvCost,
            summary.TotalGrossMarginAmount,
            summary.OverallGrossMarginPercent,
            summary.TotalItemsSold));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportReconciliation(
        IReadOnlyList<ReconciliationDivergenceItemDto> items,
        ReconciliationDivergenceSummaryDto summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Origem;Data Tx;Descrição;Valor Esperado (R$);Valor Real (R$);Divergência (R$);Tipo;Dias Pendentes;Status;Filial");

        foreach (var item in items)
        {
            sb.AppendLine(string.Format(PtBrCulture,
                "\"{0}\";{1:dd/MM/yyyy};\"{2}\";{3:F2};{4:F2};{5:F2};{6};{7};{8};\"{9}\"",
                Escape(item.Source),
                item.TransactionDate,
                Escape(item.Description),
                item.ExpectedAmount,
                item.ActualAmount,
                item.DiscrepancyAmount,
                item.DiscrepancyType,
                item.DaysPending,
                item.Status,
                Escape(item.BranchName)));
        }

        sb.AppendLine();
        sb.AppendLine("--- RESUMO GERAL ---;;;;");
        sb.AppendLine("Itens Bancários Pendentes;Itens Adquirentes Pendentes;Divergência MDR (R$);Total Pendente (R$)");
        sb.AppendLine(string.Format(PtBrCulture,
            "{0};{1};{2:F2};{3:F2}",
            summary.TotalUnreconciledBankItems,
            summary.TotalUnreconciledAcquirerItems,
            summary.TotalMdrDiscrepancyAmount,
            summary.TotalPendingAmount));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportConsolidatedStatement(
        IReadOnlyList<ConsolidatedStatementItemDto> items,
        ConsolidatedStatementSummaryDto summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Data Movimento;Descrição;Tipo;Categoria;Valor (R$);Conta;Origem;Filial");

        foreach (var item in items)
        {
            sb.AppendLine(string.Format(PtBrCulture,
                "{0:dd/MM/yyyy HH:mm};\"{1}\";{2};\"{3}\";{4:F2};\"{5}\";\"{6}\";\"{7}\"",
                item.MovementDate,
                Escape(item.Description),
                item.Type,
                Escape(item.Category),
                item.Amount,
                Escape(item.AccountName),
                Escape(item.Origin),
                Escape(item.BranchName)));
        }

        sb.AppendLine();
        sb.AppendLine("--- SÍNTESE DEMONSTRATIVO CONSOLIDADO ---;;;;");
        sb.AppendLine("Total Entradas (R$);Total Saídas (R$);Resultado Líquido (R$)");
        sb.AppendLine(string.Format(PtBrCulture,
            "{0:F2};{1:F2};{2:F2}",
            summary.TotalInflows,
            summary.TotalOutflows,
            summary.NetCashFlow));

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return (bytes, ComputeHash(bytes), items.Count);
    }

    private static string Escape(string str)
    {
        if (string.IsNullOrEmpty(str)) return string.Empty;
        return str.Replace("\"", "\"\"");
    }

    private static string ComputeHash(byte[] content)
    {
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(content);
        return Convert.ToHexString(hash);
    }
}
