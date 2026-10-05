using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.FinancialPeriod;

public sealed class FinancialPeriodLockedException : Exception
{
    public Guid TenantId { get; }
    public Guid BranchId { get; }
    public int Year { get; }
    public int Month { get; }
    public string Operation { get; }

    public FinancialPeriodLockedException(Guid tenantId, Guid branchId, int year, int month, string operation, string message)
        : base(message)
    {
        TenantId = tenantId;
        BranchId = branchId;
        Year = year;
        Month = month;
        Operation = operation;
    }
}

public interface IFinancialPeriodLockGuard
{
    Task ValidateCanMutateAsync(
        Guid tenantId,
        Guid branchId,
        DateOnly competencyDate,
        string operationName,
        string? sourceEntityId = null,
        CancellationToken cancellationToken = default);
}
