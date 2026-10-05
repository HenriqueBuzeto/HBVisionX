using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Financial;

public sealed class DreStatementService
{
    private readonly AppDbContext _context;

    public DreStatementService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<DreStatementDto> GenerateStatementAsync(
        DreReportFilter filter,
        string tenantName = "Ótica ERP SaaS",
        string branchScopeLabel = "Consolidado Autorizado",
        string requestedBy = "Sistema",
        CancellationToken cancellationToken = default)
    {
        var startDateTimeOffset = new DateTimeOffset(filter.StartDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var endDateTimeOffset = new DateTimeOffset(filter.EndDate.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);

        // -------------------------------------------------------------
        // 1. Vendas Concluídas no Período (Regime de Competência: SoldAt)
        // -------------------------------------------------------------
        var salesQuery = _context.Sales
            .AsNoTracking()
            .Include(s => s.Items)
            .Where(s => s.TenantId == filter.TenantId
                     && (s.Status == "completed" || s.Status == "COMPLETED")
                     && s.SoldAt.HasValue
                     && s.SoldAt.Value >= startDateTimeOffset
                     && s.SoldAt.Value <= endDateTimeOffset);

        if (filter.BranchId.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.BranchId == filter.BranchId.Value);
        }
        else if (filter.AllowedBranchIds != null && filter.AllowedBranchIds.Count > 0)
        {
            salesQuery = salesQuery.Where(s => filter.AllowedBranchIds.Contains(s.BranchId));
        }

        var salesList = await salesQuery.ToListAsync(cancellationToken);

        // -------------------------------------------------------------
        // 2. Devoluções no Período (Regime de Competência do Evento: CreatedAt)
        // -------------------------------------------------------------
        var returnsQuery = _context.Returns
            .AsNoTracking()
            .Include(r => r.Items)
            .Where(r => r.TenantId == filter.TenantId
                     && (r.Status == ReturnStatus.Approved || r.Status == ReturnStatus.Completed || r.Status == "approved" || r.Status == "completed")
                     && r.CreatedAt >= startDateTimeOffset
                     && r.CreatedAt <= endDateTimeOffset);

        if (filter.BranchId.HasValue)
        {
            returnsQuery = returnsQuery.Where(r => r.BranchId == filter.BranchId.Value);
        }
        else if (filter.AllowedBranchIds != null && filter.AllowedBranchIds.Count > 0)
        {
            returnsQuery = returnsQuery.Where(r => filter.AllowedBranchIds.Contains(r.BranchId));
        }

        var returnsList = await returnsQuery.ToListAsync(cancellationToken);

        // -------------------------------------------------------------
        // 3. Contas a Pagar no Período (Regime de Competência: CompetenceDate)
        // -------------------------------------------------------------
        var payablesQuery = _context.FinancialPayables
            .AsNoTracking()
            .Include(p => p.FinancialAccount)
            .Where(p => p.TenantId == filter.TenantId
                     && p.CompetenceDate >= filter.StartDate
                     && p.CompetenceDate <= filter.EndDate
                     && p.DeletedAt == null
                     && p.Status != "canceled"
                     && p.Status != "CANCELED");

        if (filter.BranchId.HasValue)
        {
            payablesQuery = payablesQuery.Where(p => p.BranchId == filter.BranchId.Value);
        }
        else if (filter.AllowedBranchIds != null && filter.AllowedBranchIds.Count > 0)
        {
            payablesQuery = payablesQuery.Where(p => filter.AllowedBranchIds.Contains(p.BranchId));
        }

        var payablesList = await payablesQuery.ToListAsync(cancellationToken);

        // -------------------------------------------------------------
        // 4. Auditoria de Cobertura Econômica (Economic Coverage)
        // -------------------------------------------------------------
        int totalSalesCount = salesList.Count;
        var allSaleItems = salesList.SelectMany(s => s.Items).ToList();
        int totalSaleItemsCount = allSaleItems.Count;

        var itemsWithFinalCost = allSaleItems.Where(i => i.CostStatus == "FINAL" && i.TotalCostSnapshot.HasValue).ToList();
        var itemsUnavailableCost = allSaleItems.Where(i => i.CostStatus != "FINAL" || !i.TotalCostSnapshot.HasValue).ToList();

        int salesItemsWithFinalCost = itemsWithFinalCost.Count;
        int salesItemsUnavailableCost = itemsUnavailableCost.Count;

        decimal revenueWithFinalCost = itemsWithFinalCost.Sum(i => i.LineTotal);
        decimal revenueWithoutFinalCost = itemsUnavailableCost.Sum(i => i.LineTotal);

        decimal totalItemRevenue = revenueWithFinalCost + revenueWithoutFinalCost;
        decimal costCoveragePercent = totalItemRevenue > 0
            ? Math.Round((revenueWithFinalCost / totalItemRevenue) * 100m, 2)
            : (totalSaleItemsCount == 0 ? 100m : 0m);

        int totalPayablesCount = payablesList.Count;
        var classifiedPayables = payablesList.Where(p => p.FinancialAccountId.HasValue && p.FinancialAccount != null).ToList();
        var unclassifiedPayables = payablesList.Where(p => !p.FinancialAccountId.HasValue || p.FinancialAccount == null).ToList();

        int classifiedPayablesCount = classifiedPayables.Count;
        int unclassifiedPayablesCount = unclassifiedPayables.Count;

        decimal classifiedPayablesAmount = classifiedPayables.Sum(p => p.OriginalAmount > 0 ? p.OriginalAmount : p.Amount);
        decimal unclassifiedPayablesAmount = unclassifiedPayables.Sum(p => p.OriginalAmount > 0 ? p.OriginalAmount : p.Amount);
        decimal totalPayablesAmount = classifiedPayablesAmount + unclassifiedPayablesAmount;

        decimal expenseClassificationPercent = totalPayablesAmount > 0
            ? Math.Round((classifiedPayablesAmount / totalPayablesAmount) * 100m, 2)
            : (totalPayablesCount == 0 ? 100m : 0m);

        var incompleteReasons = new List<string>();
        if (salesItemsUnavailableCost > 0)
        {
            incompleteReasons.Add($"HISTORICAL_COGS_INCOMPLETE: {salesItemsUnavailableCost} de {totalSaleItemsCount} itens de venda sem custo histórico congelado (cobertura {costCoveragePercent:F1}%).");
        }
        if (unclassifiedPayablesCount > 0)
        {
            incompleteReasons.Add($"UNCLASSIFIED_PAYABLES: {unclassifiedPayablesCount} de {totalPayablesCount} títulos a pagar sem plano de contas associado (R$ {unclassifiedPayablesAmount:N2} não classificados).");
        }

        string overallStatus = "COMPLETE";
        if (incompleteReasons.Count > 0)
        {
            overallStatus = (costCoveragePercent == 0 && totalSaleItemsCount > 0) ? "UNAVAILABLE" : "PARTIAL";
        }

        var coverageDto = new DreEconomicCoverageDto(
            TotalSalesCount: totalSalesCount,
            TotalSaleItemsCount: totalSaleItemsCount,
            SalesItemsWithFinalCost: salesItemsWithFinalCost,
            SalesItemsUnavailableCost: salesItemsUnavailableCost,
            RevenueWithFinalCost: revenueWithFinalCost,
            RevenueWithoutFinalCost: revenueWithoutFinalCost,
            CostCoveragePercent: costCoveragePercent,
            TotalPayablesCount: totalPayablesCount,
            ClassifiedPayablesCount: classifiedPayablesCount,
            UnclassifiedPayablesCount: unclassifiedPayablesCount,
            ClassifiedPayablesAmount: classifiedPayablesAmount,
            UnclassifiedPayablesAmount: unclassifiedPayablesAmount,
            ExpenseClassificationPercent: expenseClassificationPercent,
            OverallStatus: overallStatus,
            IncompleteReasons: incompleteReasons
        );

        // -------------------------------------------------------------
        // 5. Cálculos Matemáticos e Reconciliação Estrita
        // -------------------------------------------------------------

        // 5.1 Receita Bruta = Soma(SubtotalAmount) das vendas concluídas (sem descontos subtraídos)
        // Se SubtotalAmount for zero ou inconsistente, usa LineTotal + DiscountAmount
        decimal grossRevenue = salesList.Sum(s => s.SubtotalAmount > 0 ? s.SubtotalAmount : (s.TotalAmount + s.DiscountAmount));

        // 5.2 Descontos Concedidos em Vendas
        decimal discounts = salesList.Sum(s => s.DiscountAmount);

        // 5.3 Devoluções Aprovadas no Período (Receita revertida)
        decimal returnsRefundAmount = returnsList.Sum(r => r.TotalRefundAmount);

        // 5.4 Receita Líquida
        // NetRevenue = GrossRevenue - Discounts - Returns
        decimal netRevenue = grossRevenue - discounts - returnsRefundAmount;

        // 5.5 Custo das Mercadorias Vendidas (CMV Histórico)
        // CMV = Custo Histórico das Vendas (Itens FINAL) - Custo Histórico das Devoluções Aprovadas
        decimal? cogs = null;
        string cogsStatus = "AVAILABLE";

        if (salesItemsUnavailableCost > 0)
        {
            cogsStatus = "PARTIAL";
        }

        // Se o usuário tem permissão de visualizar custo:
        decimal grossSaleCogs = itemsWithFinalCost.Sum(i => i.TotalCostSnapshot ?? 0m);

        var allReturnItems = returnsList.SelectMany(r => r.Items).ToList();
        decimal returnedCogs = allReturnItems
            .Where(ri => ri.HistoricalTotalCost.HasValue)
            .Sum(ri => ri.HistoricalTotalCost!.Value);

        decimal netCogs = Math.Max(0m, grossSaleCogs - returnedCogs);

        if (filter.CanViewSensitiveData)
        {
            cogs = netCogs;
        }

        // 5.6 Lucro Bruto e Margem Bruta
        decimal? grossProfit = null;
        decimal? grossMarginPercent = null;
        string grossProfitStatus = cogsStatus;

        if (filter.CanViewSensitiveData && cogs.HasValue)
        {
            grossProfit = netRevenue - cogs.Value;
            grossMarginPercent = netRevenue > 0
                ? Math.Round((grossProfit.Value / netRevenue) * 100m, 2)
                : 0m;
        }

        // 5.7 Despesas Operacionais (Plano de Contas DreBehavior == OPERATING_EXPENSE)
        // Agrupadas respeitando hierarquia do Plano de Contas
        var operatingPayables = classifiedPayables
            .Where(p => p.FinancialAccount != null && p.FinancialAccount.DreBehavior == DreBehavior.OPERATING_EXPENSE)
            .ToList();

        decimal operatingExpensesTotal = operatingPayables
            .Sum(p => p.OriginalAmount > 0 ? p.OriginalAmount : p.Amount);

        // 5.8 Resultado Operacional (EBIT)
        decimal? operatingResult = null;
        decimal? operatingMarginPercent = null;
        string operatingResultStatus = (grossProfitStatus == "COMPLETE" && unclassifiedPayablesCount == 0)
            ? "AVAILABLE"
            : (grossProfitStatus == "PARTIAL" || unclassifiedPayablesCount > 0 ? "PARTIAL" : "UNAVAILABLE");

        if (filter.CanViewSensitiveData && grossProfit.HasValue)
        {
            operatingResult = grossProfit.Value - operatingExpensesTotal;
            operatingMarginPercent = netRevenue > 0
                ? Math.Round((operatingResult.Value / netRevenue) * 100m, 2)
                : 0m;
        }

        // 5.9 Resultado Financeiro (DreBehavior == FINANCIAL_RESULT)
        var financialPayables = classifiedPayables
            .Where(p => p.FinancialAccount != null && p.FinancialAccount.DreBehavior == DreBehavior.FINANCIAL_RESULT)
            .ToList();

        decimal financialExpensesTotal = financialPayables
            .Sum(p => p.OriginalAmount > 0 ? p.OriginalAmount : p.Amount);

        // Como são payables (despesas financeiras), representam saída (negativo)
        decimal? netFinancialResult = -financialExpensesTotal;

        // -------------------------------------------------------------
        // 6. Montagem das Seções e Linhas Hierárquicas da DRE
        // -------------------------------------------------------------
        var sections = new List<DreSectionDto>();

        // SEÇÃO 1: RECEITA OPERACIONAL BRUTA
        var sec1Lines = new List<DreLineDto>
        {
            new DreLineDto(
                Code: "1",
                Label: "RECEITA BRUTA",
                Level: 1,
                Value: grossRevenue,
                Percentage: 100m,
                Status: "AVAILABLE",
                IsSubtotal: false,
                IsTotal: true,
                DrillDownAvailable: true,
                DrillDownTarget: "/vendas?status=completed"
            ),
            new DreLineDto(
                Code: "1.1",
                Label: "Venda de Produtos & Serviços Concluídos",
                Level: 2,
                Value: grossRevenue,
                Percentage: 100m,
                Status: "AVAILABLE",
                IsSubtotal: false,
                IsTotal: false,
                DrillDownAvailable: true,
                DrillDownTarget: "/vendas?status=completed"
            )
        };
        sections.Add(new DreSectionDto("SEC_GROSS_REVENUE", "RECEITA BRUTA", 1, sec1Lines));

        // SEÇÃO 2: DEDUÇÕES DA RECEITA BRUTA
        decimal totalDeductions = discounts + returnsRefundAmount;
        var sec2Lines = new List<DreLineDto>
        {
            new DreLineDto(
                Code: "2",
                Label: "(-) DEDUÇÕES DA RECEITA BRUTA",
                Level: 1,
                Value: totalDeductions > 0 ? -totalDeductions : 0m,
                Percentage: grossRevenue > 0 ? Math.Round((totalDeductions / grossRevenue) * 100m, 2) : 0m,
                Status: "AVAILABLE",
                IsSubtotal: false,
                IsTotal: true,
                DrillDownAvailable: false
            ),
            new DreLineDto(
                Code: "2.1",
                Label: "(-) Descontos Concedidos",
                Level: 2,
                Value: discounts > 0 ? -discounts : 0m,
                Percentage: grossRevenue > 0 ? Math.Round((discounts / grossRevenue) * 100m, 2) : 0m,
                Status: "AVAILABLE",
                IsSubtotal: false,
                IsTotal: false,
                DrillDownAvailable: true,
                DrillDownTarget: "/vendas?hasDiscount=true"
            ),
            new DreLineDto(
                Code: "2.2",
                Label: "(-) Devoluções & Cancelamentos Comerciais",
                Level: 2,
                Value: returnsRefundAmount > 0 ? -returnsRefundAmount : 0m,
                Percentage: grossRevenue > 0 ? Math.Round((returnsRefundAmount / grossRevenue) * 100m, 2) : 0m,
                Status: "AVAILABLE",
                IsSubtotal: false,
                IsTotal: false,
                DrillDownAvailable: true,
                DrillDownTarget: "/trocas-devolucoes"
            ),
            new DreLineDto(
                Code: "2.3",
                Label: "(-) Tributos sobre Vendas",
                Level: 2,
                Value: null, // DEFERRED / NOT AVAILABLE (SEM fallback fictício de 6%)
                Percentage: null,
                Status: "UNAVAILABLE",
                IsSubtotal: false,
                IsTotal: false,
                DrillDownAvailable: false
            )
        };
        sections.Add(new DreSectionDto("SEC_DEDUCTIONS", "DEDUÇÕES DA RECEITA", 2, sec2Lines));

        // SEÇÃO 3: RECEITA LÍQUIDA
        var sec3Lines = new List<DreLineDto>
        {
            new DreLineDto(
                Code: "3",
                Label: "(=) RECEITA LÍQUIDA",
                Level: 1,
                Value: netRevenue,
                Percentage: 100m,
                Status: "AVAILABLE",
                IsSubtotal: false,
                IsTotal: true,
                DrillDownAvailable: false
            )
        };
        sections.Add(new DreSectionDto("SEC_NET_REVENUE", "RECEITA LÍQUIDA", 3, sec3Lines));

        // SEÇÃO 4: CUSTO DAS MERCADORIAS VENDIDAS (CMV)
        var sec4Lines = new List<DreLineDto>
        {
            new DreLineDto(
                Code: "4",
                Label: "(-) CUSTO DAS MERCADORIAS VENDIDAS (CMV)",
                Level: 1,
                Value: filter.CanViewSensitiveData && cogs.HasValue ? (cogs.Value > 0 ? -cogs.Value : 0m) : null,
                Percentage: filter.CanViewSensitiveData && cogs.HasValue && netRevenue > 0
                    ? Math.Round((cogs.Value / netRevenue) * 100m, 2)
                    : null,
                Status: filter.CanViewSensitiveData ? cogsStatus : "UNAVAILABLE",
                IsSubtotal: false,
                IsTotal: true,
                DrillDownAvailable: filter.CanViewSensitiveData,
                DrillDownTarget: "/relatorios/estoque"
            ),
            new DreLineDto(
                Code: "4.1",
                Label: "Custo Histórico Baixado nas Vendas",
                Level: 2,
                Value: filter.CanViewSensitiveData && grossSaleCogs > 0 ? -grossSaleCogs : (filter.CanViewSensitiveData ? 0m : (decimal?)null),
                Percentage: filter.CanViewSensitiveData && netRevenue > 0 ? Math.Round((grossSaleCogs / netRevenue) * 100m, 2) : null,
                Status: filter.CanViewSensitiveData ? cogsStatus : "UNAVAILABLE",
                IsSubtotal: false,
                IsTotal: false,
                DrillDownAvailable: filter.CanViewSensitiveData
            ),
            new DreLineDto(
                Code: "4.2",
                Label: "(+) Reversão de CMV por Devoluções",
                Level: 2,
                Value: filter.CanViewSensitiveData && returnedCogs > 0 ? returnedCogs : (filter.CanViewSensitiveData ? 0m : (decimal?)null),
                Percentage: filter.CanViewSensitiveData && netRevenue > 0 ? Math.Round((returnedCogs / netRevenue) * 100m, 2) : null,
                Status: filter.CanViewSensitiveData ? "AVAILABLE" : "UNAVAILABLE",
                IsSubtotal: false,
                IsTotal: false,
                DrillDownAvailable: filter.CanViewSensitiveData
            )
        };
        sections.Add(new DreSectionDto("SEC_COGS", "CUSTO DAS MERCADORIAS VENDIDAS", 4, sec4Lines));

        // SEÇÃO 5: LUCRO BRUTO
        var sec5Lines = new List<DreLineDto>
        {
            new DreLineDto(
                Code: "5",
                Label: "(=) LUCRO BRUTO",
                Level: 1,
                Value: grossProfit,
                Percentage: grossMarginPercent,
                Status: filter.CanViewSensitiveData ? grossProfitStatus : "UNAVAILABLE",
                IsSubtotal: false,
                IsTotal: true,
                DrillDownAvailable: false
            )
        };
        sections.Add(new DreSectionDto("SEC_GROSS_PROFIT", "LUCRO BRUTO", 5, sec5Lines));

        // SEÇÃO 6: DESPESAS OPERACIONAIS (HIERARQUIA DINÂMICA DO PLANO DE CONTAS)
        var sec6Lines = new List<DreLineDto>
        {
            new DreLineDto(
                Code: "6",
                Label: "(-) DESPESAS OPERACIONAIS",
                Level: 1,
                Value: filter.CanViewSensitiveData ? (operatingExpensesTotal > 0 ? -operatingExpensesTotal : 0m) : null,
                Percentage: filter.CanViewSensitiveData && netRevenue > 0 ? Math.Round((operatingExpensesTotal / netRevenue) * 100m, 2) : null,
                Status: filter.CanViewSensitiveData ? (unclassifiedPayablesCount > 0 ? "PARTIAL" : "AVAILABLE") : "UNAVAILABLE",
                IsSubtotal: false,
                IsTotal: true,
                DrillDownAvailable: filter.CanViewSensitiveData,
                DrillDownTarget: "/financeiro/contas-pagar"
            )
        };

        if (filter.CanViewSensitiveData)
        {
            // Agrupar por Conta Financeira Pai / Conta
            var payablesByAccount = operatingPayables
                .GroupBy(p => p.FinancialAccount!)
                .OrderBy(g => g.Key.Code)
                .ThenBy(g => g.Key.SortOrder)
                .ToList();

            foreach (var grp in payablesByAccount)
            {
                var account = grp.Key;
                decimal acctTotal = grp.Sum(p => p.OriginalAmount > 0 ? p.OriginalAmount : p.Amount);
                sec6Lines.Add(new DreLineDto(
                    Code: $"6.{account.Code}",
                    Label: $"{account.Code} - {account.Name}",
                    Level: Math.Clamp(account.Level + 1, 2, 4),
                    Value: acctTotal > 0 ? -acctTotal : 0m,
                    Percentage: netRevenue > 0 ? Math.Round((acctTotal / netRevenue) * 100m, 2) : 0m,
                    Status: "AVAILABLE",
                    IsSubtotal: false,
                    IsTotal: false,
                    DrillDownAvailable: true,
                    DrillDownTarget: $"/financeiro/contas-pagar?accountId={account.Id}"
                ));
            }
        }
        sections.Add(new DreSectionDto("SEC_OPERATING_EXPENSES", "DESPESAS OPERACIONAIS", 6, sec6Lines));

        // SEÇÃO 7: RESULTADO OPERACIONAL
        var sec7Lines = new List<DreLineDto>
        {
            new DreLineDto(
                Code: "7",
                Label: "(=) RESULTADO OPERACIONAL",
                Level: 1,
                Value: operatingResult,
                Percentage: operatingMarginPercent,
                Status: filter.CanViewSensitiveData ? operatingResultStatus : "UNAVAILABLE",
                IsSubtotal: false,
                IsTotal: true,
                DrillDownAvailable: false
            )
        };
        sections.Add(new DreSectionDto("SEC_OPERATING_RESULT", "RESULTADO OPERACIONAL", 7, sec7Lines));

        // SEÇÃO 8: RESULTADO FINANCEIRO (SE HOUVER CONTAS CLASSIFICADAS)
        if (financialPayables.Count > 0)
        {
            var sec8Lines = new List<DreLineDto>
            {
                new DreLineDto(
                    Code: "8",
                    Label: "(+/-) RESULTADO FINANCEIRO LÍQUIDO",
                    Level: 1,
                    Value: filter.CanViewSensitiveData ? netFinancialResult : null,
                    Percentage: filter.CanViewSensitiveData && netRevenue > 0 && netFinancialResult.HasValue
                        ? Math.Round((Math.Abs(netFinancialResult.Value) / netRevenue) * 100m, 2)
                        : null,
                    Status: filter.CanViewSensitiveData ? "AVAILABLE" : "UNAVAILABLE",
                    IsSubtotal: false,
                    IsTotal: true,
                    DrillDownAvailable: filter.CanViewSensitiveData,
                    DrillDownTarget: "/financeiro/contas-pagar"
                )
            };
            sections.Add(new DreSectionDto("SEC_FINANCIAL_RESULT", "RESULTADO FINANCEIRO", 8, sec8Lines));
        }

        // Summary
        var summaryDto = new DreSummaryDto(
            GrossRevenue: grossRevenue,
            Deductions: totalDeductions,
            NetRevenue: netRevenue,
            Cogs: filter.CanViewSensitiveData ? cogs : null,
            GrossProfit: filter.CanViewSensitiveData ? grossProfit : null,
            GrossMarginPercent: filter.CanViewSensitiveData ? grossMarginPercent : null,
            OperatingExpenses: filter.CanViewSensitiveData ? operatingExpensesTotal : null,
            OperatingResult: filter.CanViewSensitiveData ? operatingResult : null,
            OperatingMarginPercent: filter.CanViewSensitiveData ? operatingMarginPercent : null,
            NetFinancialResult: filter.CanViewSensitiveData ? netFinancialResult : null,
            OverallStatus: overallStatus
        );

        var metadataDto = new DreMetadataDto(
            TenantName: tenantName,
            BranchScopeLabel: branchScopeLabel,
            StartDate: filter.StartDate,
            EndDate: filter.EndDate,
            Regime: "Competência Gerencial",
            GeneratedAt: DateTimeOffset.UtcNow,
            GeneratedBy: requestedBy,
            CanViewSensitiveData: filter.CanViewSensitiveData
        );

        return new DreStatementDto(
            Metadata: metadataDto,
            Coverage: coverageDto,
            Sections: sections,
            Summary: summaryDto
        );
    }
}
