using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases;

public sealed record RequiredApprovalLevel(
    int Level,
    int Sequence,
    string? RequiredRole,
    decimal MinimumAmount,
    decimal MaximumAmount,
    bool RequiresDistinctApprover,
    bool AllowsOwnApproval
);

public sealed record ApprovalPlan(
    IReadOnlyList<RequiredApprovalLevel> Levels,
    bool AllowsOwnApproval,
    bool RequiresDistinctApprovers
);

public interface IPurchaseApprovalPolicyService
{
    Task<ApprovalPlan> GetApprovalPlanAsync(Guid tenantId, Guid branchId, decimal orderAmount, Guid userId, CancellationToken cancellationToken);
}
