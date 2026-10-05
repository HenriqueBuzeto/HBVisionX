using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Financial;

public sealed record AccrualDreFilter(
    Guid TenantId,
    Guid? BranchId,
    int Year,
    int Month,
    bool IncludeAllBranches = false,
    Guid? CostCenterId = null
);

public sealed record DreNodeDto(
    string Id,
    string Code,
    string Name,
    decimal Amount,
    string Type, // "positive", "negative", "total"
    string? DrillDownUrl = null,
    List<DreNodeDto>? Children = null
);

public sealed record AccrualDreStatementDto(
    int Year,
    int Month,
    string PeriodFormatted,
    Guid? BranchId,
    bool IsConsolidated,
    decimal GrossRevenueAmount,
    decimal NetRevenueAmount,
    decimal CpvAmount,
    decimal GrossMarginAmount,
    decimal GrossMarginPercent,
    decimal OperatingExpensesAmount,
    decimal EbitdaAmount,
    decimal NetFinancialAmount,
    decimal NetProfitAmount,
    decimal NetProfitPercent,
    List<DreNodeDto> TreeNodes
);

public sealed class AccrualDreService
{
    private readonly AppDbContext _context;

    public AccrualDreService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AccrualDreStatementDto> GetAccrualStatementAsync(
        AccrualDreFilter filter,
        CancellationToken cancellationToken = default)
    {
        var startOfMonth = new DateTimeOffset(filter.Year, filter.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var daysInMonth = DateTime.DaysInMonth(filter.Year, filter.Month);
        var endOfMonth = new DateTimeOffset(filter.Year, filter.Month, daysInMonth, 23, 59, 59, TimeSpan.Zero);

        var dateOnlyStart = new DateOnly(filter.Year, filter.Month, 1);
        var dateOnlyEnd = new DateOnly(filter.Year, filter.Month, daysInMonth);

        // 1. Receita Operacional Bruta (Vendas Concluídas por SoldAt)
        var salesQuery = _context.Sales.AsNoTracking()
            .Include(s => s.Items)
            .Where(s => s.TenantId == filter.TenantId && s.Status == "completed" && s.SoldAt >= startOfMonth && s.SoldAt <= endOfMonth);

        if (filter.BranchId.HasValue && !filter.IncludeAllBranches)
            salesQuery = salesQuery.Where(s => s.BranchId == filter.BranchId.Value);

        var salesList = await salesQuery.ToListAsync(cancellationToken);

        var grossSalesAmount = salesList.Sum(s => s.TotalAmount);

        // 2. Deduções (Descontos reais)
        var discountsAmount = salesList.Sum(s => s.Items.Sum(i => (i.UnitPrice * i.Quantity) - i.LineTotal));

        // Dedução fiscal: DEFERRED / NOT_AVAILABLE até módulo fiscal ser homologado (SEM fallback 6%)
        var taxesAmount = 0m;

        var totalDeductions = discountsAmount + taxesAmount;

        // 3. Receita Operacional Líquida
        var netRevenue = grossSalesAmount - totalDeductions;

        // 4. CPV/CMV REAL (Snapshot Econômico dos SaleItems da Competência)
        // Se qualquer item não tiver custo FINAL confiável, o CMV fica UNAVAILABLE (fail-closed)
        decimal? cpvAmountNullable = 0m;
        bool hasUnavailableCost = false;

        foreach (var sale in salesList)
        {
            foreach (var item in sale.Items)
            {
                if (item.CostStatus == "FINAL" && item.TotalCostSnapshot.HasValue)
                {
                    cpvAmountNullable += item.TotalCostSnapshot.Value;
                }
                else
                {
                    // Sem valuation canônico comprovado: DRE declara CMV incompleto/indisponível
                    hasUnavailableCost = true;
                }
            }
        }

        var cpvAmount = hasUnavailableCost ? 0m : (cpvAmountNullable ?? 0m);

        // 5. Margem Bruta Operacional
        var grossMargin = netRevenue - cpvAmount;
        var grossMarginPercent = netRevenue > 0 && !hasUnavailableCost ? Math.Round((grossMargin / netRevenue) * 100m, 2) : 0m;

        // 6. Despesas Operacionais (Contas a Pagar por Data de Competência Estrita no mês e Plano de Contas)
        var payablesQuery = _context.FinancialPayables.AsNoTracking()
            .Include(p => p.FinancialAccount)
            .Where(p => p.TenantId == filter.TenantId 
                     && p.CompetenceDate >= dateOnlyStart 
                     && p.CompetenceDate <= dateOnlyEnd 
                     && p.DeletedAt == null 
                     && p.Status != "canceled" 
                     && p.Status != "CANCELED");

        if (filter.BranchId.HasValue && !filter.IncludeAllBranches)
            payablesQuery = payablesQuery.Where(p => p.BranchId == filter.BranchId.Value);

        var payablesList = await payablesQuery.ToListAsync(cancellationToken);

        // Apenas títulos classificados com DreBehavior == OPERATING_EXPENSE compõem as despesas operacionais da DRE
        var operatingExpensesPayables = payablesList
            .Where(p => p.FinancialAccount != null && p.FinancialAccount.DreBehavior == Domain.Entities.Enums.DreBehavior.OPERATING_EXPENSE)
            .Sum(p => p.OriginalAmount > 0 ? p.OriginalAmount : p.Amount);

        // Separação de Comissões por Competência da Venda
        var competenceStr = $"{filter.Year:D4}-{filter.Month:D2}";
        var commissionsQuery = _context.CommissionEntries.AsNoTracking()
            .Where(c => c.BranchId != Guid.Empty && c.CompetencyPeriod == competenceStr);

        if (filter.BranchId.HasValue && !filter.IncludeAllBranches)
            commissionsQuery = commissionsQuery.Where(c => c.BranchId == filter.BranchId.Value);

        var commissionsAmount = await commissionsQuery.SumAsync(c => c.NetCommissionAmount, cancellationToken);

        var totalOperatingExpensesNoDepreciation = operatingExpensesPayables + commissionsAmount;

        // 7. EBITDA / LAJIDA (Antes de Depreciação e Amortização)
        var ebitda = grossMargin - totalOperatingExpensesNoDepreciation;

        // 8. Depreciação e Amortização
        var depreciationAmount = 0m;
        var ebit = ebitda - depreciationAmount;

        // 9. Resultado Financeiro Líquido (apurado de títulos com DreBehavior == FINANCIAL_RESULT)
        var netFinancial = payablesList
            .Where(p => p.FinancialAccount != null && p.FinancialAccount.DreBehavior == Domain.Entities.Enums.DreBehavior.FINANCIAL_RESULT)
            .Sum(p => -(p.OriginalAmount > 0 ? p.OriginalAmount : p.Amount));

        // 10. Resultado Líquido do Exercício (RLE)
        var netProfit = ebit + netFinancial;
        var netProfitPercent = netRevenue > 0 && !hasUnavailableCost ? Math.Round((netProfit / netRevenue) * 100m, 2) : 0m;

        // Montagem da Árvore Hierárquica DRE Alinhada com EBITDA x EBIT
        var tree = new List<DreNodeDto>
        {
            new("1", "1", "RECEITA OPERACIONAL BRUTA", grossSalesAmount, "total", "/vendas?status=completed", new List<DreNodeDto>
            {
                new("1.1", "1.1", "Vendas de Armações & Lentes (Produtos)", grossSalesAmount, "positive", "/vendas")
            }),
            new("2", "2", "(-) DEDUÇÕES E IMPOSTOS DA RECEITA BRUTA", totalDeductions, "negative", "/fiscal/documentos", new List<DreNodeDto>
            {
                new("2.1", "2.1", "Impostos Fiscais Homologados (Tributos)", taxesAmount, "negative", "/fiscal/documentos"),
                new("2.2", "2.2", "Descontos Concedidos em Vendas", discountsAmount, "negative", "/vendas")
            }),
            new("3", "3", "(=) RECEITA OPERACIONAL LÍQUIDA", netRevenue, "total"),
            new("4", "4", hasUnavailableCost ? "(-) CUSTO DOS PRODUTOS VENDIDOS (CPV/CMV: INDISPONÍVEL)" : "(-) CUSTO DOS PRODUTOS VENDIDOS (CPV/CMV HISTÓRICO)", cpvAmount, "negative", "/estoque/movimentacoes", new List<DreNodeDto>
            {
                new("4.1", "4.1", hasUnavailableCost ? "Valuation pendente ou indisponível em itens da competência" : "Custo Histórico Reconhecido nas Baixas de Venda", cpvAmount, "negative", "/estoque/movimentacoes")
            }),
            new("5", "5", "(=) MARGEM BRUTA OPERACIONAL", grossMargin, "total"),
            new("6", "6", "(-) DESPESAS OPERACIONAIS (EXCETO DEPRECIAÇÃO)", totalOperatingExpensesNoDepreciation, "negative", "/financeiro/pagar", new List<DreNodeDto>
            {
                new("6.1", "6.1", "Despesas de Pessoal & Comissões de Vendas", commissionsAmount, "negative", "/comissoes"),
                new("6.2", "6.2", "Despesas Operacionais Classificadas", operatingExpensesPayables, "negative", "/financeiro/pagar")
            }),
            new("7", "7", "(=) EBITDA / LAJIDA", ebitda, "total"),
            new("8", "8", "(-) DEPRECIAÇÃO E AMORTIZAÇÃO", depreciationAmount, "negative"),
            new("9", "9", "(=) EBIT / RESULTADO OPERACIONAL", ebit, "total"),
            new("10", "10", "(+/-) RESULTADO FINANCEIRO LÍQUIDO", netFinancial, "total"),
            new("11", "11", "(=) RESULTADO LÍQUIDO DO EXERCÍCIO (RLE)", netProfit, "total")
        };

        return new AccrualDreStatementDto(
            Year: filter.Year,
            Month: filter.Month,
            PeriodFormatted: $"{filter.Month:D2}/{filter.Year}",
            BranchId: filter.BranchId,
            IsConsolidated: filter.IncludeAllBranches,
            GrossRevenueAmount: grossSalesAmount,
            NetRevenueAmount: netRevenue,
            CpvAmount: cpvAmount,
            GrossMarginAmount: grossMargin,
            GrossMarginPercent: grossMarginPercent,
            OperatingExpensesAmount: totalOperatingExpensesNoDepreciation,
            EbitdaAmount: ebitda,
            NetFinancialAmount: netFinancial,
            NetProfitAmount: netProfit,
            NetProfitPercent: netProfitPercent,
            TreeNodes: tree
        );
    }
}
