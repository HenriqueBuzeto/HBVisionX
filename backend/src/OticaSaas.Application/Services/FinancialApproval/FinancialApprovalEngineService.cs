using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.FinancialApproval.Dtos;
using OticaSaas.Application.Services.FinancialApproval.Executors;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.FinancialApproval;

public sealed class SelfApprovalBlockedException : Exception
{
    public SelfApprovalBlockedException(string message) : base(message) { }
}

public sealed class ApprovalStepSequenceException : Exception
{
    public ApprovalStepSequenceException(string message) : base(message) { }
}

public sealed class ApprovalSnapshotMismatchException : Exception
{
    public ApprovalSnapshotMismatchException(string message) : base(message) { }
}

public sealed class ApprovalPolicyAmbiguityException : Exception
{
    public ApprovalPolicyAmbiguityException(string message) : base(message) { }
}

public sealed class FinancialApprovalEngineService
{
    private readonly AppDbContext _context;
    private readonly IEnumerable<IFinancialApprovalOperationExecutor> _executors;
    private readonly ILogger<FinancialApprovalEngineService> _logger;

    public FinancialApprovalEngineService(
        AppDbContext context,
        IEnumerable<IFinancialApprovalOperationExecutor> executors,
        ILogger<FinancialApprovalEngineService> logger)
    {
        _context = context;
        _executors = executors;
        _logger = logger;
    }

    #region 1. Selection & Request Creation
    public async Task<ApprovalRequestDto> EvaluateAndCreateRequestAsync(
        CreateApprovalRequestInputDto input,
        CancellationToken cancellationToken = default)
    {
        // Deterministic Policy Selection: TenantId, BranchId, OperationType, MinAmount <= RequestedAmount <= MaxAmount, IsActive == true
        var candidatePolicies = await _context.FinancialApprovalPolicies
            .AsNoTracking()
            .Where(p => p.TenantId == input.TenantId
                     && (p.BranchId == null || p.BranchId == input.BranchId)
                     && p.OperationType == input.OperationType
                     && p.IsActive
                     && input.RequestedAmount >= p.MinAmount
                     && input.RequestedAmount <= p.MaxAmount)
            .OrderByDescending(p => p.PriorityOrder)
            .ThenByDescending(p => p.MinAmount)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        if (candidatePolicies.Count == 0)
        {
            throw new InvalidOperationException($"Nenhuma política de alçada ativa encontrada para a operação {input.OperationType} e valor {input.RequestedAmount:C}.");
        }

        // Detect ambiguity: if top two policies have identical PriorityOrder and MinAmount, fail explicitly
        if (candidatePolicies.Count > 1 && 
            candidatePolicies[0].PriorityOrder == candidatePolicies[1].PriorityOrder && 
            candidatePolicies[0].MinAmount == candidatePolicies[1].MinAmount)
        {
            throw new ApprovalPolicyAmbiguityException($"Ambiguidade de políticas de alçada para a operação {input.OperationType}. Defina prioridades distintas.");
        }

        var policy = candidatePolicies[0];
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(policy.SlaMinutes > 0 ? policy.SlaMinutes : 1440);

        var request = new FinancialApprovalRequest
        {
            TenantId = input.TenantId,
            BranchId = input.BranchId,
            PolicyId = policy.Id,
            OperationType = input.OperationType,
            SourceEntityType = input.SourceEntityType,
            SourceEntityId = input.SourceEntityId,
            SourceNumber = input.SourceNumber,
            RequestedAmount = input.RequestedAmount,
            RequestedByUserId = input.RequestedByUserId,
            RequestedAt = now,
            Reason = input.Reason,
            PayloadSnapshotJson = input.PayloadSnapshotJson,
            Status = FinancialApprovalRequestStatus.PENDING,
            ExpiresAt = expiresAt
        };

        // Create ordered steps based on Policy RequiredApprovalsCount
        for (int i = 1; i <= policy.RequiredApprovalsCount; i++)
        {
            request.Steps.Add(new FinancialApprovalStep
            {
                StepOrder = i,
                RequiredPermissionCode = policy.RequiredPermissionCode,
                Status = ApprovalStepStatus.PENDING
            });
        }

        // Initial Audit Log
        request.AuditLogs.Add(new FinancialApprovalAuditLog
        {
            Action = "REQUEST_CREATED",
            StepOrder = 0,
            PerformedByUserId = input.RequestedByUserId,
            Timestamp = now,
            PolicyVersionApplied = $"v{policy.PriorityOrder}",
            Comment = "Solicitação de alçada criada e submetida."
        });

        _context.FinancialApprovalRequests.Add(request);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Solicitação de alçada {RequestId} criada para {OperationType} por {User}", request.Id, request.OperationType, input.RequestedByUserId);
        return MapToDto(request);
    }
    #endregion

    #region 2. Step Decision Processing (Approve / Reject)
    public async Task<ApprovalRequestDto> ProcessStepDecisionAsync(
        MakeDecisionInputDto input,
        CancellationToken cancellationToken = default)
    {
        var request = await _context.FinancialApprovalRequests
            .Include(r => r.Policy)
            .Include(r => r.Steps)
            .Include(r => r.AuditLogs)
            .FirstOrDefaultAsync(r => r.Id == input.RequestId, cancellationToken);

        if (request == null) throw new KeyNotFoundException("Solicitação de alçada não encontrada.");

        var now = DateTimeOffset.UtcNow;

        // 1. Expiration check
        if (request.ExpiresAt <= now && request.Status == FinancialApprovalRequestStatus.PENDING)
        {
            request.Status = FinancialApprovalRequestStatus.EXPIRED;
            var expireLog = new FinancialApprovalAuditLog
            {
                RequestId = request.Id,
                Action = "REQUEST_EXPIRED",
                StepOrder = 0,
                PerformedByUserId = "SYSTEM_EXPIRE",
                Timestamp = now,
                Comment = "Solicitação expirou antes da conclusão."
            };
            request.AuditLogs.Add(expireLog);
            _context.FinancialApprovalAuditLogs.Add(expireLog);
            await _context.SaveChangesAsync(cancellationToken);
            throw new InvalidOperationException("Esta solicitação de alçada expirou e não pode mais receber decisões.");
        }

        if (request.Status != FinancialApprovalRequestStatus.PENDING && request.Status != FinancialApprovalRequestStatus.IN_REVIEW)
        {
            throw new InvalidOperationException($"Não é possível tomar decisões em uma solicitação com status {request.Status}.");
        }

        // 2. Maker-Checker Enforcement at Backend Level
        if (!request.Policy!.AllowSelfApproval && string.Equals(request.RequestedByUserId, input.ApproverUserId, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Tentativa de auto-aprovação bloqueada pelo Maker-Checker. Solicitação: {RequestId}, Usuário: {User}", request.Id, input.ApproverUserId);
            throw new SelfApprovalBlockedException("O solicitante não pode aprovar a própria solicitação de alçada (Maker-Checker).");
        }

        // 3. Find target step
        var targetStep = request.Steps.FirstOrDefault(s => s.Id == input.StepId);
        if (targetStep == null) throw new KeyNotFoundException("Passo de aprovação não encontrado.");

        // 4. Idempotency Check
        if (targetStep.Status != ApprovalStepStatus.PENDING)
        {
            _logger.LogInformation("Decisão duplicada/idempotente ignorada para o passo {StepId}", input.StepId);
            return MapToDto(request);
        }

        // 5. Rigid Sequence Check: Step 2 cannot be approved before Step 1
        var lowestPendingStep = request.Steps.Where(s => s.Status == ApprovalStepStatus.PENDING).OrderBy(s => s.StepOrder).FirstOrDefault();
        if (lowestPendingStep == null || lowestPendingStep.Id != targetStep.Id)
        {
            throw new ApprovalStepSequenceException($"O passo {targetStep.StepOrder} não é o próximo passo pendente. Complete o passo {lowestPendingStep?.StepOrder} primeiro.");
        }

        // 6. Apply Decision
        if (!input.Approve)
        {
            // Terminal Rejection
            targetStep.Status = ApprovalStepStatus.REJECTED;
            targetStep.DecidedByUserId = input.ApproverUserId;
            targetStep.DecidedAt = now;
            targetStep.DecisionComment = input.Comment;

            request.Status = FinancialApprovalRequestStatus.REJECTED;

            var rejectLog = new FinancialApprovalAuditLog
            {
                RequestId = request.Id,
                Action = "STEP_REJECTED",
                StepOrder = targetStep.StepOrder,
                PerformedByUserId = input.ApproverUserId,
                Timestamp = now,
                IpAddress = input.IpAddress,
                Comment = input.Comment ?? "Solicitação rejeitada"
            };
            request.AuditLogs.Add(rejectLog);
            _context.FinancialApprovalAuditLogs.Add(rejectLog);

            _logger.LogInformation("Solicitação {RequestId} foi REJEITADA no passo {StepOrder}", request.Id, targetStep.StepOrder);
        }
        else
        {
            targetStep.Status = ApprovalStepStatus.APPROVED;
            targetStep.DecidedByUserId = input.ApproverUserId;
            targetStep.DecidedAt = now;
            targetStep.DecisionComment = input.Comment;

            var stepApprovedLog = new FinancialApprovalAuditLog
            {
                RequestId = request.Id,
                Action = "STEP_APPROVED",
                StepOrder = targetStep.StepOrder,
                PerformedByUserId = input.ApproverUserId,
                Timestamp = now,
                IpAddress = input.IpAddress,
                Comment = input.Comment
            };
            request.AuditLogs.Add(stepApprovedLog);
            _context.FinancialApprovalAuditLogs.Add(stepApprovedLog);

            // Check if all steps are approved
            bool allApproved = request.Steps.All(s => s.Status == ApprovalStepStatus.APPROVED);
            if (allApproved)
            {
                request.Status = FinancialApprovalRequestStatus.APPROVED;
                var reqApprovedLog = new FinancialApprovalAuditLog
                {
                    RequestId = request.Id,
                    Action = "REQUEST_APPROVED",
                    StepOrder = 0,
                    PerformedByUserId = input.ApproverUserId,
                    Timestamp = now,
                    Comment = "Todos os passos foram aprovados com sucesso."
                };
                request.AuditLogs.Add(reqApprovedLog);
                _context.FinancialApprovalAuditLogs.Add(reqApprovedLog);
            }
            else
            {
                request.Status = FinancialApprovalRequestStatus.IN_REVIEW;
            }
        }

        // Increment OCC Version
        request.Version++;

        await _context.SaveChangesAsync(cancellationToken);

        // Automatic Execution if status is APPROVED
        if (request.Status == FinancialApprovalRequestStatus.APPROVED)
        {
            await ExecuteApprovedRequestAsync(request, cancellationToken);
        }

        return MapToDto(request);
    }
    #endregion

    #region 3. Execution of Approved Request
    public async Task ExecuteApprovedRequestAsync(
        FinancialApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Status != FinancialApprovalRequestStatus.APPROVED)
        {
            throw new InvalidOperationException("Apenas solicitações com status APPROVED podem ser executadas.");
        }

        var now = DateTimeOffset.UtcNow;
        request.Status = FinancialApprovalRequestStatus.EXECUTING;
        var execStartLog = new FinancialApprovalAuditLog
        {
            RequestId = request.Id,
            Action = "EXECUTION_STARTED",
            StepOrder = 0,
            PerformedByUserId = "SYSTEM_EXECUTOR",
            Timestamp = now
        };
        request.AuditLogs.Add(execStartLog);
        _context.FinancialApprovalAuditLogs.Add(execStartLog);
        await _context.SaveChangesAsync(cancellationToken);

        var executor = _executors.FirstOrDefault(e => e.OperationType == request.OperationType);
        if (executor == null)
        {
            _logger.LogWarning("Nenhum executor de operação registrado para {OperationType}", request.OperationType);
            request.Status = FinancialApprovalRequestStatus.APPROVED; // Keep approved for manual execution
            await _context.SaveChangesAsync(cancellationToken);
            return;
        }

        try
        {
            await executor.ExecuteAsync(request, cancellationToken);

            request.Status = FinancialApprovalRequestStatus.EXECUTED;
            request.ExecutedAt = DateTimeOffset.UtcNow;
            var execSuccessLog = new FinancialApprovalAuditLog
            {
                RequestId = request.Id,
                Action = "EXECUTION_SUCCEEDED",
                StepOrder = 0,
                PerformedByUserId = "SYSTEM_EXECUTOR",
                Timestamp = DateTimeOffset.UtcNow
            };
            request.AuditLogs.Add(execSuccessLog);
            _context.FinancialApprovalAuditLogs.Add(execSuccessLog);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao executar operação da solicitação {RequestId}", request.Id);
            request.Status = FinancialApprovalRequestStatus.EXECUTION_FAILED;
            request.ExecutionErrorMessage = ex.Message;
            var execFailedLog = new FinancialApprovalAuditLog
            {
                RequestId = request.Id,
                Action = "EXECUTION_FAILED",
                StepOrder = 0,
                PerformedByUserId = "SYSTEM_EXECUTOR",
                Timestamp = DateTimeOffset.UtcNow,
                Comment = ex.Message
            };
            request.AuditLogs.Add(execFailedLog);
            _context.FinancialApprovalAuditLogs.Add(execFailedLog);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
    #endregion

    #region DTO Mapper
    private static ApprovalRequestDto MapToDto(FinancialApprovalRequest r) => new(
        r.Id, r.TenantId, r.BranchId, r.PolicyId, r.OperationType, r.SourceEntityType, r.SourceEntityId,
        r.SourceNumber, r.RequestedAmount, r.RequestedByUserId, r.RequestedAt, r.Reason, r.PayloadSnapshotJson,
        r.Status, r.ExpiresAt, r.Version, r.ExecutedAt, r.ExecutionErrorMessage,
        r.Steps.OrderBy(s => s.StepOrder).Select(s => new ApprovalStepDto(s.Id, s.StepOrder, s.RequiredPermissionCode, s.Status, s.DecidedByUserId, s.DecidedAt, s.DecisionComment)).ToList(),
        r.AuditLogs.OrderBy(a => a.Timestamp).Select(a => new ApprovalAuditLogDto(a.Id, a.Action, a.StepOrder, a.PerformedByUserId, a.Timestamp, a.Comment, a.DetailsJson)).ToList()
    );
    #endregion
}
