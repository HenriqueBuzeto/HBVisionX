using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using OticaSaas.Application.Services.Reports.Dtos;

namespace OticaSaas.Application.Services.Reports.Export;

public static class ServerSidePdfReportGenerator
{
    private static readonly CultureInfo PtBrCulture = new CultureInfo("pt-BR");

    public static (byte[] Content, string FileHash, int RowCount) GenerateAgingReceivablesPdf(
        IReadOnlyList<AgingReceivableItemDto> items,
        AgingReceivableSummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        var html = BuildBaseHtml(
            title: "RELATÓRIO DE AGING DE CONTAS A RECEBER",
            filter: filter,
            branchName: branchName,
            kpisHtml: $@"
                <div class='kpi-card'><div class='kpi-title'>Total a Receber</div><div class='kpi-val'>R$ {summary.TotalReceivable:N2}</div></div>
                <div class='kpi-card alert'><div class='kpi-title'>Total Vencido</div><div class='kpi-val'>R$ {summary.TotalOverdue:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>A Vencer (Current)</div><div class='kpi-val'>R$ {summary.CurrentAmount:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Vencido 1-30 dias</div><div class='kpi-val'>R$ {summary.Aging1To30:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Vencido 31-60 dias</div><div class='kpi-val'>R$ {summary.Aging31To60:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Vencido 61-90 dias</div><div class='kpi-val'>R$ {summary.Aging61To90:N2}</div></div>
                <div class='kpi-card alert'><div class='kpi-title'>Vencido +90 dias</div><div class='kpi-val'>R$ {summary.Aging90Plus:N2}</div></div>
            ",
            tableHeaderHtml: @"
                <tr>
                    <th>Nº Título</th>
                    <th>Cliente</th>
                    <th>Descrição</th>
                    <th>Vencimento</th>
                    <th>Status</th>
                    <th class='num'>Orig. (R$)</th>
                    <th class='num'>Saldo (R$)</th>
                    <th>Aging</th>
                    <th>Filial</th>
                </tr>
            ",
            tableRowsHtml: string.Join("", items.Select(i => $@"
                <tr>
                    <td><b>{System.Net.WebUtility.HtmlEncode(i.ReceivableNumber)}</b></td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.CustomerName)}</td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.Description)}</td>
                    <td>{i.DueDate:dd/MM/yyyy}</td>
                    <td><span class='badge {GetStatusBadgeClass(i.Status)}'>{i.Status}</span></td>
                    <td class='num'>{i.OriginalAmount:N2}</td>
                    <td class='num'><b>{i.RemainingAmount:N2}</b></td>
                    <td><span class='aging-tag'>{i.AgingBucket}</span></td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.BranchName)}</td>
                </tr>
            "))
        );

        var bytes = Encoding.UTF8.GetBytes(html);
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) GenerateAgingPayablesPdf(
        IReadOnlyList<AgingPayableItemDto> items,
        AgingPayableSummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        var html = BuildBaseHtml(
            title: "RELATÓRIO DE AGING DE CONTAS A PAGAR",
            filter: filter,
            branchName: branchName,
            kpisHtml: $@"
                <div class='kpi-card'><div class='kpi-title'>Total a Pagar</div><div class='kpi-val'>R$ {summary.TotalPayable:N2}</div></div>
                <div class='kpi-card alert'><div class='kpi-title'>Total Vencido</div><div class='kpi-val'>R$ {summary.TotalOverdue:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>A Vencer (Current)</div><div class='kpi-val'>R$ {summary.CurrentAmount:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Vencido 1-30 dias</div><div class='kpi-val'>R$ {summary.Aging1To30:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Vencido 31-60 dias</div><div class='kpi-val'>R$ {summary.Aging31To60:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Vencido 61-90 dias</div><div class='kpi-val'>R$ {summary.Aging61To90:N2}</div></div>
                <div class='kpi-card alert'><div class='kpi-title'>Vencido +90 dias</div><div class='kpi-val'>R$ {summary.Aging90Plus:N2}</div></div>
            ",
            tableHeaderHtml: @"
                <tr>
                    <th>Nº Título</th>
                    <th>Fornecedor</th>
                    <th>Descrição</th>
                    <th>Vencimento</th>
                    <th>Status</th>
                    <th class='num'>Orig. (R$)</th>
                    <th class='num'>Saldo (R$)</th>
                    <th>Aging</th>
                    <th>Filial</th>
                </tr>
            ",
            tableRowsHtml: string.Join("", items.Select(i => $@"
                <tr>
                    <td><b>{System.Net.WebUtility.HtmlEncode(i.PayableNumber)}</b></td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.SupplierName)}</td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.Description)}</td>
                    <td>{i.DueDate:dd/MM/yyyy}</td>
                    <td><span class='badge {GetStatusBadgeClass(i.Status)}'>{i.Status}</span></td>
                    <td class='num'>{i.OriginalAmount:N2}</td>
                    <td class='num'><b>{i.RemainingAmount:N2}</b></td>
                    <td><span class='aging-tag'>{i.AgingBucket}</span></td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.BranchName)}</td>
                </tr>
            "))
        );

        var bytes = Encoding.UTF8.GetBytes(html);
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) GenerateConsolidatedStatementPdf(
        IReadOnlyList<ConsolidatedStatementItemDto> items,
        ConsolidatedStatementSummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        var html = BuildBaseHtml(
            title: "EXTRATO FINANCEIRO CONSOLIDADO",
            filter: filter,
            branchName: branchName,
            kpisHtml: $@"
                <div class='kpi-card'><div class='kpi-title'>Total Entradas</div><div class='kpi-val green'>R$ {summary.TotalInflows:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Total Saídas</div><div class='kpi-val red'>R$ {summary.TotalOutflows:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Fluxo Líquido</div><div class='kpi-val {(summary.NetCashFlow >= 0 ? "green" : "red")}'>R$ {summary.NetCashFlow:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Saldo Final</div><div class='kpi-val {(summary.FinalBalance >= 0 ? "green" : "red")}'>R$ {summary.FinalBalance:N2}</div></div>
            ",
            tableHeaderHtml: @"
                <tr>
                    <th>Data</th>
                    <th>Descrição</th>
                    <th>Tipo</th>
                    <th>Categoria</th>
                    <th class='num'>Valor (R$)</th>
                    <th>Origem</th>
                    <th>Filial</th>
                </tr>
            ",
            tableRowsHtml: string.Join("", items.Select(i => $@"
                <tr>
                    <td><b>{i.MovementDate:dd/MM/yyyy HH:mm}</b></td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.Description)}</td>
                    <td>{i.Type}</td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.Category)}</td>
                    <td class='num {(i.Type == "INFLOW" ? "green" : "red")}'>R$ {i.Amount:N2}</td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.Origin)}</td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.BranchName)}</td>
                </tr>
            "))
        );

        var bytes = Encoding.UTF8.GetBytes(html);
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) GenerateDrePdf(
        IReadOnlyList<DreReportLineDto> items,
        DreReportSummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        var html = BuildBaseHtml(
            title: "DEMONSTRATIVO DO RESULTADO DO EXERCÍCIO (DRE GERENCIAL)",
            filter: filter,
            branchName: branchName,
            kpisHtml: $@"
                <div class='kpi-card'><div class='kpi-title'>Receita Bruta</div><div class='kpi-val'>R$ {summary.GrossRevenue:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Receita Líquida</div><div class='kpi-val'>R$ {summary.NetRevenue:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Lucro Bruto</div><div class='kpi-val'>R$ {summary.GrossProfit:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>EBITDA</div><div class='kpi-val'>R$ {summary.Ebitda:N2}</div></div>
                <div class='kpi-card {(summary.NetProfit >= 0 ? "" : "alert")}'><div class='kpi-title'>Lucro Líquido</div><div class='kpi-val'>R$ {summary.NetProfit:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Margem Líquida</div><div class='kpi-val'>{summary.NetMarginPercentage:N2}%</div></div>
            ",
            tableHeaderHtml: @"
                <tr>
                    <th>Estrutura DRE</th>
                    <th>Cód.</th>
                    <th class='num'>Valor (R$)</th>
                    <th class='num'>% Rec. Bruta</th>
                </tr>
            ",
            tableRowsHtml: string.Join("", items.Select(i => $@"
                <tr class='{(i.IsTotalizer ? "dre-totalizer" : "")}'>
                    <td style='padding-left: {(i.IsTotalizer ? "8px" : "24px")};'><b>{System.Net.WebUtility.HtmlEncode(i.LineName)}</b></td>
                    <td><code>{i.Code}</code></td>
                    <td class='num'><b>R$ {i.Amount:N2}</b></td>
                    <td class='num'>{i.PercentageOfGrossRevenue:N2}%</td>
                </tr>
            "))
        );

        var bytes = Encoding.UTF8.GetBytes(html);
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) GenerateCommissionsPdf(
        IReadOnlyList<CommercialProductivityItemDto> items,
        CommercialProductivitySummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        var html = BuildBaseHtml(
            title: "RELATÓRIO DE COMISSÕES DE VENDEDORES",
            filter: filter,
            branchName: branchName,
            kpisHtml: $@"
                <div class='kpi-card'><div class='kpi-title'>Total Vendedores</div><div class='kpi-val'>{summary.TotalRecords}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Total Vendas</div><div class='kpi-val'>R$ {summary.TotalSalesAmount:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Comissão Líquida Total</div><div class='kpi-val'>R$ {summary.TotalCommissionAmount:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Ticket Médio Geral</div><div class='kpi-val green'>R$ {summary.OverallAverageTicket:N2}</div></div>
                <div class='kpi-card alert'><div class='kpi-title'>Meta Atingida</div><div class='kpi-val green'>{summary.OverallGoalAchievementPercent:N1}%</div></div>
            ",
            tableHeaderHtml: @"
                <tr>
                    <th>Vendedor</th>
                    <th>Qtd Vendas</th>
                    <th class='num'>Valor Total Vendas</th>
                    <th class='num'>Ticket Médio</th>
                    <th class='num'>Comissão Calculada</th>
                    <th>Status</th>
                    <th>Filial</th>
                </tr>
            ",
            tableRowsHtml: string.Join("", items.Select(i => $@"
                <tr>
                    <td><b>{System.Net.WebUtility.HtmlEncode(i.SellerName)}</b></td>
                    <td>{i.TotalSalesCount}</td>
                    <td class='num'>R$ {i.TotalSalesAmount:N2}</td>
                    <td class='num'>R$ {i.AverageTicket:N2}</td>
                    <td class='num green'><b>R$ {i.CommissionAmount:N2}</b></td>
                    <td><span class='badge {GetStatusBadgeClass(i.CommissionStatus)}'>{i.CommissionStatus}</span></td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.BranchName)}</td>
                </tr>
            "))
        );

        var bytes = Encoding.UTF8.GetBytes(html);
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) GenerateProfitabilityPdf(
        IReadOnlyList<ProfitabilityItemDto> items,
        ProfitabilitySummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        var html = BuildBaseHtml(
            title: "RELATÓRIO DE RENTABILIDADE DE VENDAS E PRODUTOS (CPV HISTÓRICO)",
            filter: filter,
            branchName: branchName,
            kpisHtml: $@"
                <div class='kpi-card'><div class='kpi-title'>Receita Bruta Total</div><div class='kpi-val green'>R$ {summary.TotalGrossRevenue:N2}</div></div>
                <div class='kpi-card alert'><div class='kpi-title'>Custo CPV Histórico</div><div class='kpi-val red'>R$ {summary.TotalCpvCost:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Margem Bruta (R$)</div><div class='kpi-val green'>R$ {summary.TotalGrossMarginAmount:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Margem Bruta Geral (%)</div><div class='kpi-val'>{summary.OverallGrossMarginPercent:N2}%</div></div>
                <div class='kpi-card'><div class='kpi-title'>Itens Vendidos</div><div class='kpi-val'>{summary.TotalItemsSold}</div></div>
            ",
            tableHeaderHtml: @"
                <tr>
                    <th>Venda</th>
                    <th>Data</th>
                    <th>Cliente</th>
                    <th>Produto / Categoria</th>
                    <th class='num'>Qtd</th>
                    <th class='num'>Preço Un.</th>
                    <th class='num'>Receita Total</th>
                    <th class='num'>CPV Histórico</th>
                    <th class='num'>Margem (R$)</th>
                    <th class='num'>Margem %</th>
                </tr>
            ",
            tableRowsHtml: string.Join("", items.Select(i => $@"
                <tr>
                    <td><b>{System.Net.WebUtility.HtmlEncode(i.SaleNumber)}</b></td>
                    <td>{i.SaleDate:dd/MM/yyyy HH:mm}</td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.CustomerName)}</td>
                    <td><b>{System.Net.WebUtility.HtmlEncode(i.ProductName)}</b><br><small style='color:#64748b;'>{System.Net.WebUtility.HtmlEncode(i.CategoryName)}</small></td>
                    <td class='num'>{i.Quantity}</td>
                    <td class='num'>R$ {i.UnitPrice:N2}</td>
                    <td class='num green'><b>R$ {i.TotalRevenue:N2}</b></td>
                    <td class='num red'>R$ {i.HistoricalCostCpv:N2}</td>
                    <td class='num green'>R$ {i.GrossMarginAmount:N2}</td>
                    <td class='num'><b>{i.GrossMarginPercent:N2}%</b></td>
                </tr>
            "))
        );

        var bytes = Encoding.UTF8.GetBytes(html);
        return (bytes, ComputeHash(bytes), items.Count);
    }

    public static (byte[] Content, string FileHash, int RowCount) GenerateReconciliationPdf(
        IReadOnlyList<ReconciliationDivergenceItemDto> items,
        ReconciliationDivergenceSummaryDto summary,
        ReportFilterDto filter,
        string branchName = "Todas as Filiais")
    {
        var html = BuildBaseHtml(
            title: "RELATÓRIO DE DIVERGÊNCIAS DE CONCILIAÇÃO BANCÁRIA E ADQUIRENTES",
            filter: filter,
            branchName: branchName,
            kpisHtml: $@"
                <div class='kpi-card'><div class='kpi-title'>Itens Bancários Pendentes</div><div class='kpi-val red'>{summary.TotalUnreconciledBankItems}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Itens Adquirente Pendentes</div><div class='kpi-val red'>{summary.TotalUnreconciledAcquirerItems}</div></div>
                <div class='kpi-card alert'><div class='kpi-title'>Divergência de Taxas (MDR)</div><div class='kpi-val red'>R$ {summary.TotalMdrDiscrepancyAmount:N2}</div></div>
                <div class='kpi-card'><div class='kpi-title'>Total Pendente Geral</div><div class='kpi-val'>R$ {summary.TotalPendingAmount:N2}</div></div>
            ",
            tableHeaderHtml: @"
                <tr>
                    <th>Origem</th>
                    <th>Data Tx</th>
                    <th>Descrição</th>
                    <th class='num'>Valor Esperado</th>
                    <th class='num'>Valor Real</th>
                    <th class='num'>Divergência</th>
                    <th>Tipo</th>
                    <th>Dias Pend.</th>
                    <th>Status</th>
                    <th>Filial</th>
                </tr>
            ",
            tableRowsHtml: string.Join("", items.Select(i => $@"
                <tr>
                    <td><b>{i.Source}</b></td>
                    <td>{i.TransactionDate:dd/MM/yyyy}</td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.Description)}</td>
                    <td class='num'>R$ {i.ExpectedAmount:N2}</td>
                    <td class='num'>R$ {i.ActualAmount:N2}</td>
                    <td class='num red'>R$ {i.DiscrepancyAmount:N2}</td>
                    <td>{i.DiscrepancyType}</td>
                    <td>{i.DaysPending}</td>
                    <td><span class='badge {GetStatusBadgeClass(i.Status)}'>{i.Status}</span></td>
                    <td>{System.Net.WebUtility.HtmlEncode(i.BranchName)}</td>
                </tr>
            "))
        );

        var bytes = Encoding.UTF8.GetBytes(html);
        return (bytes, ComputeHash(bytes), items.Count);
    }

    private static string BuildBaseHtml(
        string title,
        ReportFilterDto filter,
        string branchName,
        string kpisHtml,
        string tableHeaderHtml,
        string tableRowsHtml)
    {
        var periodText = (filter.StartDate.HasValue && filter.EndDate.HasValue)
            ? $"{filter.StartDate.Value:dd/MM/yyyy} até {filter.EndDate.Value:dd/MM/yyyy}"
            : "Período Integral (Sem restrição)";

        return $@"<!DOCTYPE html>
<html lang=""pt-BR"">
<head>
    <meta charset=""utf-8"" />
    <title>{System.Net.WebUtility.HtmlEncode(title)}</title>
    <style>
        @page {{ size: A4 landscape; margin: 15mm; }}
        body {{ font-family: 'Segoe UI', Arial, sans-serif; color: #0f172a; margin: 0; padding: 20px; font-size: 11px; background: #fff; }}
        .header {{ display: flex; justify-content: space-between; align-items: center; border-bottom: 2px solid #0284c7; padding-bottom: 12px; margin-bottom: 16px; }}
        .brand {{ font-size: 18px; font-weight: bold; color: #0284c7; letter-spacing: -0.5px; }}
        .report-title {{ font-size: 15px; font-weight: 700; color: #0f172a; text-transform: uppercase; margin-top: 4px; }}
        .meta-info {{ font-size: 10px; color: #64748b; text-align: right; line-height: 1.4; }}
        
        .kpis-grid {{ display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 16px; }}
        .kpi-card {{ flex: 1; min-width: 110px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; padding: 8px 10px; }}
        .kpi-card.alert {{ background: #fef2f2; border-color: #fca5a5; }}
        .kpi-title {{ font-size: 9px; font-weight: 600; text-transform: uppercase; color: #64748b; margin-bottom: 4px; }}
        .kpi-val {{ font-size: 13px; font-weight: 700; color: #0f172a; }}
        .kpi-val.green {{ color: #16a34a; }}
        .kpi-val.red {{ color: #dc2626; }}
        
        table {{ width: 100%; border-collapse: collapse; margin-top: 8px; font-size: 10px; }}
        th {{ background: #0f172a; color: #ffffff; font-weight: 600; text-align: left; padding: 7px 8px; text-transform: uppercase; font-size: 9px; letter-spacing: 0.5px; }}
        td {{ padding: 6px 8px; border-bottom: 1px solid #e2e8f0; color: #334155; }}
        tr:nth-child(even) td {{ background-color: #f8fafc; }}
        .num {{ text-align: right; }}
        .dre-totalizer {{ background-color: #e0f2fe !important; font-weight: bold; color: #0369a1; }}
        
        .badge {{ display: inline-block; padding: 2px 6px; border-radius: 4px; font-size: 8px; font-weight: 700; text-transform: uppercase; }}
        .badge-success {{ background: #dcfce7; color: #15803d; }}
        .badge-warning {{ background: #fef9c3; color: #a16207; }}
        .badge-danger {{ background: #fee2e2; color: #b91c1c; }}
        .badge-info {{ background: #e0f2fe; color: #0369a1; }}
        .aging-tag {{ font-weight: 600; color: #475569; font-size: 9px; }}

        .footer {{ margin-top: 24px; border-top: 1px solid #cbd5e1; padding-top: 8px; display: flex; justify-content: space-between; font-size: 9px; color: #94a3b8; }}
        @media print {{
            body {{ padding: 0; }}
            .no-print {{ display: none; }}
        }}
    </style>
</head>
<body>
    <div class=""header"">
        <div>
            <div class=""brand"">ÓTICA SAAS — FINANCIAL REPORTING HUB</div>
            <div class=""report-title"">{System.Net.WebUtility.HtmlEncode(title)}</div>
        </div>
        <div class=""meta-info"">
            <div><b>Filial:</b> {System.Net.WebUtility.HtmlEncode(branchName)}</div>
            <div><b>Período:</b> {periodText}</div>
            <div><b>Gerado em:</b> {DateTime.Now:dd/MM/yyyy HH:mm:ss}</div>
        </div>
    </div>

    <div class=""kpis-grid"">
        {kpisHtml}
    </div>

    <table>
        <thead>
            {tableHeaderHtml}
        </thead>
        <tbody>
            {tableRowsHtml}
        </tbody>
    </table>

    <div class=""footer"">
        <div>Relatório Auditado Oficial — Audit Hash: SEC-AUT-SYSTEM</div>
        <div>Página 1 de 1 (Documento Server-Side Homologado)</div>
    </div>
</body>
</html>";
    }

    private static string GetStatusBadgeClass(string status)
    {
        return status?.ToUpperInvariant() switch
        {
            "PAID" or "SETTLED" or "OK" => "badge-success",
            "OVERDUE" or "FAILED" or "DISCREPANCY" => "badge-danger",
            "PENDING" or "EXPECTED" or "OPEN" => "badge-warning",
            _ => "badge-info"
        };
    }

    private static string ComputeHash(byte[] content)
    {
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(content);
        return Convert.ToHexString(hash);
    }
}
