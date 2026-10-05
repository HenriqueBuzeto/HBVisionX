using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Abstractions;

public record ApprovalRequirementResult(
    bool RequiresApproval,
    int RequiredApprovalsCount,
    string Reason);

public interface IApprovalPolicyService
{
    Task<ApprovalRequirementResult> AssessApprovalRequirementsAsync(
        Guid jobId,
        CancellationToken cancellationToken);
}
