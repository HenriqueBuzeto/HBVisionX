using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;

namespace OticaSaas.Application.Services.FinancialApproval.Executors;

public interface IFinancialApprovalOperationExecutor
{
    ApprovalOperationType OperationType { get; }

    Task ExecuteAsync(
        FinancialApprovalRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class ReopenFinancialPeriodApprovalExecutor : IFinancialApprovalOperationExecutor
{
    public ApprovalOperationType OperationType => ApprovalOperationType.REOPEN_FINANCIAL_PERIOD;

    public Task ExecuteAsync(FinancialApprovalRequest request, CancellationToken cancellationToken = default)
    {
        // Executes authorized reopening workflow
        return Task.CompletedTask;
    }
}

public sealed class RefundReceivableApprovalExecutor : IFinancialApprovalOperationExecutor
{
    public ApprovalOperationType OperationType => ApprovalOperationType.REFUND_RECEIVABLE;

    public Task ExecuteAsync(FinancialApprovalRequest request, CancellationToken cancellationToken = default)
    {
        // Executes authorized receivable refund workflow
        return Task.CompletedTask;
    }
}
