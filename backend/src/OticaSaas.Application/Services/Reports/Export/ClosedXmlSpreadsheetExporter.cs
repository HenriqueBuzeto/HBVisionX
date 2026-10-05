using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using ClosedXML.Excel;
using OticaSaas.Application.Services.Reports.Dtos;

namespace OticaSaas.Application.Services.Reports.Export;

public static class ClosedXmlSpreadsheetExporter
{
    public static (byte[] Content, string FileHash, int RowCount) ExportAgingReceivables(
        IReadOnlyList<AgingReceivableItemDto> items,
        AgingReceivableSummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        using var workbook = new XLWorkbook();
        
        // Sheet 1: Resumo Executivo
        var summarySheet = workbook.Worksheets.Add("Resumo Executivo");
        AddHeaderAndParameters(summarySheet, "AGING DE CONTAS A RECEBER", filter, branchName);

        summarySheet.Cell(6, 1).Value = "Métrica / Faixa Aging";
        summarySheet.Cell(6, 2).Value = "Valor Total (R$)";
        summarySheet.Row(6).Style.Font.Bold = true;
        summarySheet.Row(6).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
        summarySheet.Row(6).Style.Font.FontColor = XLColor.White;

        int row = 7;
        AddSummaryRow(summarySheet, ref row, "Total a Receber", summary.TotalReceivable);
        AddSummaryRow(summarySheet, ref row, "Total Vencido", summary.TotalOverdue);
        AddSummaryRow(summarySheet, ref row, "A Vencer (Current)", summary.CurrentAmount);
        AddSummaryRow(summarySheet, ref row, "Vencido 1 a 30 dias", summary.Aging1To30);
        AddSummaryRow(summarySheet, ref row, "Vencido 31 a 60 dias", summary.Aging31To60);
        AddSummaryRow(summarySheet, ref row, "Vencido 61 a 90 dias", summary.Aging61To90);
        AddSummaryRow(summarySheet, ref row, "Vencido +90 dias", summary.Aging90Plus);
        summarySheet.Columns().AdjustToContents();

        // Sheet 2: Detalhamento de Títulos
        var dataSheet = workbook.Worksheets.Add("Detalhamento de Títulos");
        string[] headers = { "Número", "Descrição", "Cliente", "Vencimento", "Emissão", "Status", "Valor Original", "Saldo Restante", "Atraso (Dias)", "Faixa Aging", "Filial" };
        AddDataHeader(dataSheet, headers);

        int dataRow = 2;
        foreach (var item in items)
        {
            dataSheet.Cell(dataRow, 1).Value = item.ReceivableNumber;
            dataSheet.Cell(dataRow, 2).Value = item.Description;
            dataSheet.Cell(dataRow, 3).Value = item.CustomerName;
            dataSheet.Cell(dataRow, 4).Value = item.DueDate.ToDateTime(TimeOnly.MinValue);
            dataSheet.Cell(dataRow, 4).Style.DateFormat.Format = "dd/MM/yyyy";
            dataSheet.Cell(dataRow, 5).Value = item.IssueDate.ToDateTime(TimeOnly.MinValue);
            dataSheet.Cell(dataRow, 5).Style.DateFormat.Format = "dd/MM/yyyy";
            dataSheet.Cell(dataRow, 6).Value = item.Status;
            
            dataSheet.Cell(dataRow, 7).Value = item.OriginalAmount;
            dataSheet.Cell(dataRow, 7).Style.NumberFormat.Format = "R$ #,##0.00";
            
            dataSheet.Cell(dataRow, 8).Value = item.RemainingAmount;
            dataSheet.Cell(dataRow, 8).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 9).Value = item.DaysOverdue;
            dataSheet.Cell(dataRow, 10).Value = item.AgingBucket;
            dataSheet.Cell(dataRow, 11).Value = item.BranchName;
            dataRow++;
        }
        dataSheet.Columns().AdjustToContents();

        return SaveWorkbook(workbook, items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportAgingPayables(
        IReadOnlyList<AgingPayableItemDto> items,
        AgingPayableSummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        using var workbook = new XLWorkbook();
        
        var summarySheet = workbook.Worksheets.Add("Resumo Executivo");
        AddHeaderAndParameters(summarySheet, "AGING DE CONTAS A PAGAR", filter, branchName);

        summarySheet.Cell(6, 1).Value = "Métrica / Faixa Aging";
        summarySheet.Cell(6, 2).Value = "Valor Total (R$)";
        summarySheet.Row(6).Style.Font.Bold = true;
        summarySheet.Row(6).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
        summarySheet.Row(6).Style.Font.FontColor = XLColor.White;

        int row = 7;
        AddSummaryRow(summarySheet, ref row, "Total a Pagar", summary.TotalPayable);
        AddSummaryRow(summarySheet, ref row, "Total Vencido", summary.TotalOverdue);
        AddSummaryRow(summarySheet, ref row, "A Vencer (Current)", summary.CurrentAmount);
        AddSummaryRow(summarySheet, ref row, "Vencido 1 a 30 dias", summary.Aging1To30);
        AddSummaryRow(summarySheet, ref row, "Vencido 31 a 60 dias", summary.Aging31To60);
        AddSummaryRow(summarySheet, ref row, "Vencido 61 a 90 dias", summary.Aging61To90);
        AddSummaryRow(summarySheet, ref row, "Vencido +90 dias", summary.Aging90Plus);
        summarySheet.Columns().AdjustToContents();

        var dataSheet = workbook.Worksheets.Add("Detalhamento de Títulos");
        string[] headers = { "Número", "Descrição", "Fornecedor", "Vencimento", "Emissão", "Status", "Valor Original", "Saldo Restante", "Atraso (Dias)", "Faixa Aging", "Filial" };
        AddDataHeader(dataSheet, headers);

        int dataRow = 2;
        foreach (var item in items)
        {
            dataSheet.Cell(dataRow, 1).Value = item.PayableNumber;
            dataSheet.Cell(dataRow, 2).Value = item.Description;
            dataSheet.Cell(dataRow, 3).Value = item.SupplierName;
            dataSheet.Cell(dataRow, 4).Value = item.DueDate.ToDateTime(TimeOnly.MinValue);
            dataSheet.Cell(dataRow, 4).Style.DateFormat.Format = "dd/MM/yyyy";
            dataSheet.Cell(dataRow, 5).Value = item.IssueDate.ToDateTime(TimeOnly.MinValue);
            dataSheet.Cell(dataRow, 5).Style.DateFormat.Format = "dd/MM/yyyy";
            dataSheet.Cell(dataRow, 6).Value = item.Status;
            
            dataSheet.Cell(dataRow, 7).Value = item.OriginalAmount;
            dataSheet.Cell(dataRow, 7).Style.NumberFormat.Format = "R$ #,##0.00";
            
            dataSheet.Cell(dataRow, 8).Value = item.RemainingAmount;
            dataSheet.Cell(dataRow, 8).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 9).Value = item.DaysOverdue;
            dataSheet.Cell(dataRow, 10).Value = item.AgingBucket;
            dataSheet.Cell(dataRow, 11).Value = item.BranchName;
            dataRow++;
        }
        dataSheet.Columns().AdjustToContents();

        return SaveWorkbook(workbook, items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportConsolidatedStatement(
        IReadOnlyList<ConsolidatedStatementItemDto> items,
        ConsolidatedStatementSummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        using var workbook = new XLWorkbook();
        
        var summarySheet = workbook.Worksheets.Add("Resumo Executivo");
        AddHeaderAndParameters(summarySheet, "EXTRATO FINANCEIRO CONSOLIDADO", filter, branchName);

        summarySheet.Cell(6, 1).Value = "Métrica";
        summarySheet.Cell(6, 2).Value = "Valor (R$)";
        summarySheet.Row(6).Style.Font.Bold = true;
        summarySheet.Row(6).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
        summarySheet.Row(6).Style.Font.FontColor = XLColor.White;

        int row = 7;
        AddSummaryRow(summarySheet, ref row, "Total Entradas", summary.TotalInflows);
        AddSummaryRow(summarySheet, ref row, "Total Saídas", summary.TotalOutflows);
        AddSummaryRow(summarySheet, ref row, "Fluxo Líquido", summary.NetCashFlow);
        AddSummaryRow(summarySheet, ref row, "Saldo Final", summary.FinalBalance);
        summarySheet.Columns().AdjustToContents();

        var dataSheet = workbook.Worksheets.Add("Extrato de Movimentos");
        string[] headers = { "Data", "Descrição", "Tipo", "Categoria", "Valor (R$)", "Origem", "Filial" };
        AddDataHeader(dataSheet, headers);

        int dataRow = 2;
        foreach (var item in items)
        {
            dataSheet.Cell(dataRow, 1).Value = item.MovementDate.DateTime;
            dataSheet.Cell(dataRow, 1).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            
            dataSheet.Cell(dataRow, 2).Value = item.Description;
            dataSheet.Cell(dataRow, 3).Value = item.Type;
            dataSheet.Cell(dataRow, 4).Value = item.Category;

            dataSheet.Cell(dataRow, 5).Value = item.Amount;
            dataSheet.Cell(dataRow, 5).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 6).Value = item.Origin;
            dataSheet.Cell(dataRow, 7).Value = item.BranchName;
            dataRow++;
        }
        dataSheet.Columns().AdjustToContents();

        return SaveWorkbook(workbook, items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportDre(
        IReadOnlyList<DreReportLineDto> items,
        DreReportSummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        using var workbook = new XLWorkbook();
        
        var summarySheet = workbook.Worksheets.Add("Síntese DRE");
        AddHeaderAndParameters(summarySheet, "DEMONSTRATIVO DO RESULTADO DO EXERCÍCIO (DRE)", filter, branchName);

        summarySheet.Cell(6, 1).Value = "Indicador";
        summarySheet.Cell(6, 2).Value = "Valor";
        summarySheet.Row(6).Style.Font.Bold = true;
        summarySheet.Row(6).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
        summarySheet.Row(6).Style.Font.FontColor = XLColor.White;

        int row = 7;
        AddSummaryRow(summarySheet, ref row, "Receita Bruta", summary.GrossRevenue);
        AddSummaryRow(summarySheet, ref row, "Receita Líquida", summary.NetRevenue);
        AddSummaryRow(summarySheet, ref row, "Lucro Bruto", summary.GrossProfit);
        AddSummaryRow(summarySheet, ref row, "EBITDA", summary.Ebitda);
        AddSummaryRow(summarySheet, ref row, "Lucro Líquido", summary.NetProfit);
        
        summarySheet.Cell(row, 1).Value = "Margem Líquida (%)";
        summarySheet.Cell(row, 2).Value = summary.NetMarginPercentage / 100m;
        summarySheet.Cell(row, 2).Style.NumberFormat.Format = "0.00%";
        row++;

        summarySheet.Columns().AdjustToContents();

        var dataSheet = workbook.Worksheets.Add("Estrutura DRE");
        string[] headers = { "Linha DRE", "Código", "Valor (R$)", "% Receita Bruta", "É Totalizador" };
        AddDataHeader(dataSheet, headers);

        int dataRow = 2;
        foreach (var item in items)
        {
            dataSheet.Cell(dataRow, 1).Value = item.LineName;
            dataSheet.Cell(dataRow, 2).Value = item.Code;
            
            dataSheet.Cell(dataRow, 3).Value = item.Amount;
            dataSheet.Cell(dataRow, 3).Style.NumberFormat.Format = "R$ #,##0.00";
            
            dataSheet.Cell(dataRow, 4).Value = item.PercentageOfGrossRevenue / 100m;
            dataSheet.Cell(dataRow, 4).Style.NumberFormat.Format = "0.00%";

            dataSheet.Cell(dataRow, 5).Value = item.IsTotalizer ? "SIM" : "NÃO";

            if (item.IsTotalizer)
            {
                dataSheet.Row(dataRow).Style.Font.Bold = true;
                dataSheet.Row(dataRow).Style.Fill.BackgroundColor = XLColor.FromHtml("#E0F2FE");
            }

            dataRow++;
        }
        dataSheet.Columns().AdjustToContents();

        return SaveWorkbook(workbook, items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportCommissions(
        IReadOnlyList<CommercialProductivityItemDto> items,
        CommercialProductivitySummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        using var workbook = new XLWorkbook();
        
        var summarySheet = workbook.Worksheets.Add("Resumo Comercial");
        AddHeaderAndParameters(summarySheet, "PRODUÇÃO COMERCIAL E COMISSÕES", filter, branchName);

        summarySheet.Cell(6, 1).Value = "Métrica";
        summarySheet.Cell(6, 2).Value = "Valor";
        summarySheet.Row(6).Style.Font.Bold = true;
        summarySheet.Row(6).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
        summarySheet.Row(6).Style.Font.FontColor = XLColor.White;

        int row = 7;
        AddSummaryRow(summarySheet, ref row, "Total Vendas (R$)", summary.TotalSalesAmount);
        AddSummaryRow(summarySheet, ref row, "Total Comissões (R$)", summary.TotalCommissionAmount);
        AddSummaryRow(summarySheet, ref row, "Ticket Médio Geral", summary.OverallAverageTicket);
        
        summarySheet.Cell(row, 1).Value = "Atingimento Geral de Meta";
        summarySheet.Cell(row, 2).Value = summary.OverallGoalAchievementPercent / 100m;
        summarySheet.Cell(row, 2).Style.NumberFormat.Format = "0.00%";
        row++;

        summarySheet.Columns().AdjustToContents();

        var dataSheet = workbook.Worksheets.Add("Produção por Vendedor");
        string[] headers = { "Vendedor", "Qtd. Vendas", "Volume Total (R$)", "Ticket Médio (R$)", "Meta (R$)", "% Meta", "Comissão (R$)", "Status", "Filial" };
        AddDataHeader(dataSheet, headers);

        int dataRow = 2;
        foreach (var item in items)
        {
            dataSheet.Cell(dataRow, 1).Value = item.SellerName;
            dataSheet.Cell(dataRow, 2).Value = item.TotalSalesCount;
            
            dataSheet.Cell(dataRow, 3).Value = item.TotalSalesAmount;
            dataSheet.Cell(dataRow, 3).Style.NumberFormat.Format = "R$ #,##0.00";
            
            dataSheet.Cell(dataRow, 4).Value = item.AverageTicket;
            dataSheet.Cell(dataRow, 4).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 5).Value = item.SalesGoalAmount;
            dataSheet.Cell(dataRow, 5).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 6).Value = item.GoalAchievementPercent / 100m;
            dataSheet.Cell(dataRow, 6).Style.NumberFormat.Format = "0.00%";

            dataSheet.Cell(dataRow, 7).Value = item.CommissionAmount;
            dataSheet.Cell(dataRow, 7).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 8).Value = item.CommissionStatus;
            dataSheet.Cell(dataRow, 9).Value = item.BranchName;
            dataRow++;
        }
        dataSheet.Columns().AdjustToContents();

        return SaveWorkbook(workbook, items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportProfitability(
        IReadOnlyList<ProfitabilityItemDto> items,
        ProfitabilitySummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        using var workbook = new XLWorkbook();
        
        var summarySheet = workbook.Worksheets.Add("Resumo de Rentabilidade");
        AddHeaderAndParameters(summarySheet, "RENTABILIDADE DE VENDAS E PRODUTOS (CPV HISTÓRICO)", filter, branchName);

        summarySheet.Cell(6, 1).Value = "Métrica";
        summarySheet.Cell(6, 2).Value = "Valor";
        summarySheet.Row(6).Style.Font.Bold = true;
        summarySheet.Row(6).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
        summarySheet.Row(6).Style.Font.FontColor = XLColor.White;

        int row = 7;
        AddSummaryRow(summarySheet, ref row, "Receita Bruta Total", summary.TotalGrossRevenue);
        AddSummaryRow(summarySheet, ref row, "Custo CPV Histórico Total", summary.TotalCpvCost);
        AddSummaryRow(summarySheet, ref row, "Margem Bruta Total (R$)", summary.TotalGrossMarginAmount);
        
        summarySheet.Cell(row, 1).Value = "Margem Bruta Geral (%)";
        summarySheet.Cell(row, 2).Value = summary.OverallGrossMarginPercent / 100m;
        summarySheet.Cell(row, 2).Style.NumberFormat.Format = "0.00%";
        row++;

        summarySheet.Columns().AdjustToContents();

        var dataSheet = workbook.Worksheets.Add("Rentabilidade por Item");
        string[] headers = { "Venda", "Data", "Cliente", "Produto", "Categoria", "Qtd", "Preço Un.", "Receita (R$)", "CPV Histórico (R$)", "Margem Bruta (R$)", "Margem (%)", "Filial" };
        AddDataHeader(dataSheet, headers);

        int dataRow = 2;
        foreach (var item in items)
        {
            dataSheet.Cell(dataRow, 1).Value = item.SaleNumber;
            dataSheet.Cell(dataRow, 2).Value = item.SaleDate.DateTime;
            dataSheet.Cell(dataRow, 2).Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
            dataSheet.Cell(dataRow, 3).Value = item.CustomerName;
            dataSheet.Cell(dataRow, 4).Value = item.ProductName;
            dataSheet.Cell(dataRow, 5).Value = item.CategoryName;
            dataSheet.Cell(dataRow, 6).Value = item.Quantity;

            dataSheet.Cell(dataRow, 7).Value = item.UnitPrice;
            dataSheet.Cell(dataRow, 7).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 8).Value = item.TotalRevenue;
            dataSheet.Cell(dataRow, 8).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 9).Value = item.HistoricalCostCpv;
            dataSheet.Cell(dataRow, 9).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 10).Value = item.GrossMarginAmount;
            dataSheet.Cell(dataRow, 10).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 11).Value = item.GrossMarginPercent / 100m;
            dataSheet.Cell(dataRow, 11).Style.NumberFormat.Format = "0.00%";

            dataSheet.Cell(dataRow, 12).Value = item.BranchName;
            dataRow++;
        }
        dataSheet.Columns().AdjustToContents();

        return SaveWorkbook(workbook, items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) ExportCardReconciliation(
        IReadOnlyList<ReconciliationDivergenceItemDto> items,
        ReconciliationDivergenceSummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        using var workbook = new XLWorkbook();
        
        var summarySheet = workbook.Worksheets.Add("Resumo Conciliação");
        AddHeaderAndParameters(summarySheet, "CONCILIAÇÃO BANCÁRIA E ADQUIRENTES", filter, branchName);

        summarySheet.Cell(6, 1).Value = "Métrica";
        summarySheet.Cell(6, 2).Value = "Valor";
        summarySheet.Row(6).Style.Font.Bold = true;
        summarySheet.Row(6).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
        summarySheet.Row(6).Style.Font.FontColor = XLColor.White;

        int row = 7;
        AddSummaryRow(summarySheet, ref row, "Itens Bancários Pendentes", summary.TotalUnreconciledBankItems);
        AddSummaryRow(summarySheet, ref row, "Itens Adquirentes Pendentes", summary.TotalUnreconciledAcquirerItems);
        AddSummaryRow(summarySheet, ref row, "Divergência de Taxas (MDR)", summary.TotalMdrDiscrepancyAmount);
        AddSummaryRow(summarySheet, ref row, "Total Pendente Geral", summary.TotalPendingAmount);
        summarySheet.Columns().AdjustToContents();

        var dataSheet = workbook.Worksheets.Add("Divergências");
        string[] headers = { "Origem", "Data Tx", "Descrição", "Valor Esperado (R$)", "Valor Real (R$)", "Divergência (R$)", "Tipo", "Dias Pendentes", "Status", "Filial" };
        AddDataHeader(dataSheet, headers);

        int dataRow = 2;
        foreach (var item in items)
        {
            dataSheet.Cell(dataRow, 1).Value = item.Source;
            dataSheet.Cell(dataRow, 2).Value = item.TransactionDate.ToDateTime(TimeOnly.MinValue);
            dataSheet.Cell(dataRow, 2).Style.DateFormat.Format = "dd/MM/yyyy";
            dataSheet.Cell(dataRow, 3).Value = item.Description;
            
            dataSheet.Cell(dataRow, 4).Value = item.ExpectedAmount;
            dataSheet.Cell(dataRow, 4).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 5).Value = item.ActualAmount;
            dataSheet.Cell(dataRow, 5).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 6).Value = item.DiscrepancyAmount;
            dataSheet.Cell(dataRow, 6).Style.NumberFormat.Format = "R$ #,##0.00";

            dataSheet.Cell(dataRow, 7).Value = item.DiscrepancyType;
            dataSheet.Cell(dataRow, 8).Value = item.DaysPending;
            dataSheet.Cell(dataRow, 9).Value = item.Status;
            dataSheet.Cell(dataRow, 10).Value = item.BranchName;
            dataRow++;
        }
        dataSheet.Columns().AdjustToContents();

        return SaveWorkbook(workbook, items.Count);
    }

    #region Private Helpers
    private static void AddHeaderAndParameters(IXLWorksheet sheet, string title, ReportFilterDto filter, string branchName)
    {
        sheet.Cell(1, 1).Value = "ÓTICA SAAS — REPORTING HUB EXCEL";
        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 14;

        sheet.Cell(2, 1).Value = title;
        sheet.Cell(2, 1).Style.Font.Bold = true;
        sheet.Cell(2, 1).Style.Font.FontSize = 12;

        sheet.Cell(3, 1).Value = $"Filial: {branchName} | Gerado em: {DateTime.Now:dd/MM/yyyy HH:mm:ss}";
        sheet.Cell(4, 1).Value = $"Filtro Período: {(filter.StartDate.HasValue ? filter.StartDate.Value.ToString("dd/MM/yyyy") : "Sem início")} até {(filter.EndDate.HasValue ? filter.EndDate.Value.ToString("dd/MM/yyyy") : "Sem fim")}";
    }

    private static void AddSummaryRow(IXLWorksheet sheet, ref int row, string label, decimal value)
    {
        sheet.Cell(row, 1).Value = label;
        sheet.Cell(row, 2).Value = value;
        sheet.Cell(row, 2).Style.NumberFormat.Format = "R$ #,##0.00";
        row++;
    }

    private static void AddDataHeader(IXLWorksheet sheet, string[] headers)
    {
        for (int i = 0; i < headers.Length; i++)
        {
            sheet.Cell(1, i + 1).Value = headers[i];
        }
        sheet.Row(1).Style.Font.Bold = true;
        sheet.Row(1).Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
        sheet.Row(1).Style.Font.FontColor = XLColor.White;
    }

    private static (byte[] Content, string FileHash, int RowCount) SaveWorkbook(XLWorkbook workbook, int rowCount)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var bytes = stream.ToArray();
        
        using var sha256 = SHA256.Create();
        var hash = Convert.ToHexString(sha256.ComputeHash(bytes));

        return (bytes, hash, rowCount);
    }
    #endregion
}
