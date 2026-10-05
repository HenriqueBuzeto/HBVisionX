using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Services.FinancialApproval.Executors;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Budget;

public sealed class ActivateBudgetRevisionApprovalExecutor : IFinancialApprovalOperationExecutor
{
    private readonly AppDbContext _context;
    private readonly ILogger<ActivateBudgetRevisionApprovalExecutor> _logger;

    public ApprovalOperationType OperationType => ApprovalOperationType.BUDGET_REVISION_ACTIVATION;

    public ActivateBudgetRevisionApprovalExecutor(AppDbContext context, ILogger<ActivateBudgetRevisionApprovalExecutor> logger)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task ExecuteAsync(FinancialApprovalRequest request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.Status != FinancialApprovalRequestStatus.APPROVED)
            throw new InvalidOperationException($"Cannot execute budget revision activation for approval request '{request.Id}' with status '{request.Status}'. Status must be APPROVED.");

        if (!Guid.TryParse(request.SourceEntityId, out var revisionId))
            throw new InvalidOperationException($"Invalid SourceEntityId '{request.SourceEntityId}' on approval request '{request.Id}'. Expected valid Revision Guid.");

        var revision = await _context.Set<FinancialBudgetRevision>()
            .Include(r => r.Budget)
            .FirstOrDefaultAsync(r => r.Id == revisionId && r.TenantId == request.TenantId, cancellationToken);

        if (revision == null)
            throw new InvalidOperationException($"Budget revision '{revisionId}' not found for tenant '{request.TenantId}'.");

        if (revision.Status == BudgetStatus.ACTIVE && revision.IsActive)
        {
            _logger.LogInformation("Budget revision '{RevisionId}' is already ACTIVE.", revisionId);
            return;
        }

        var isRelational = _context.Database.IsRelational();
        using var transaction = isRelational ? await _context.Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            // 1. Inativar revisão anterior que estava ACTIVE (marca como SUPERSEDED)
            var activeRevisions = await _context.Set<FinancialBudgetRevision>()
                .Where(r => r.TenantId == request.TenantId && r.BudgetId == revision.BudgetId && r.IsActive)
                .ToListAsync(cancellationToken);

            foreach (var oldActive in activeRevisions)
            {
                oldActive.IsActive = false;
                oldActive.Status = BudgetStatus.SUPERSEDED;
            }

            // 2. Ativar a nova revisão aprovada
            revision.IsActive = true;
            revision.Status = BudgetStatus.ACTIVE;
            revision.ApprovedAt = DateTime.UtcNow;

            // 3. Atualizar status do Orçamento lógico
            if (revision.Budget != null)
            {
                revision.Budget.Status = BudgetStatus.ACTIVE;
            }

            await _context.SaveChangesAsync(cancellationToken);
            if (transaction != null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            _logger.LogInformation("Successfully activated Budget Revision #{RevisionNumber} (ID: {RevisionId}) for Budget '{BudgetId}' via Governance Approval Request {RequestId}.",
                revision.RevisionNumber, revision.Id, revision.BudgetId, request.Id);
        }
        catch (Exception ex)
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            _logger.LogError(ex, "Failed to activate Budget Revision '{RevisionId}' via Approval Request '{RequestId}'. Rolled back transaction.", revisionId, request.Id);
            throw;
        }
    }
}
