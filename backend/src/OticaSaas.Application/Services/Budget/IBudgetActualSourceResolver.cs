using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.Budget;

public interface IBudgetActualSourceResolver
{
    /// <summary>
    /// Calcula o valor acumulado por Competência (Accrued / DRE) roteando por BudgetNature (REVENUE, EXPENSE, CAPEX, etc.)
    /// </summary>
    Task<decimal> CalculateAccruedAsync(
        Guid tenantId,
        Guid? branchId,
        int fiscalYear,
        int? month,
        BudgetNature nature,
        Guid? accountId,
        Guid? costCenterId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Calcula o valor realizado por Fluxo de Caixa (Cash Actual / Caixa) roteando por BudgetNature (REVENUE, EXPENSE, CASH_IN, CASH_OUT, etc.)
    /// </summary>
    Task<decimal> CalculateCashActualAsync(
        Guid tenantId,
        Guid? branchId,
        int fiscalYear,
        int? month,
        BudgetNature nature,
        Guid? accountId,
        Guid? costCenterId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Calcula os compromissos abertos pendentes de reconhecimento na competência (Open Commitments net of Accrued)
    /// </summary>
    Task<decimal> CalculateOpenCommitmentsAsync(
        Guid tenantId,
        Guid? branchId,
        int fiscalYear,
        int? month,
        BudgetNature nature,
        Guid? accountId,
        Guid? costCenterId,
        CancellationToken cancellationToken = default);
}
