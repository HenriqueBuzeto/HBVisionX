using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Budget;
using OticaSaas.Application.Services.Budget.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
public class FinancialBudgetController : ControllerBase
{
    private async Task<(IActionResult? Denied, Guid TenantId)> ResolveAndValidateScopeAsync(Guid requestedTenantId, Guid? branchId, CancellationToken ct)
    {
        if (User?.Identity?.IsAuthenticated == true)
        {
            var authTenant = TenantUserResolver.GetTenantId(User, Request.Headers);
            if (requestedTenantId != Guid.Empty && requestedTenantId != authTenant)
                return (Forbid(), Guid.Empty);
            if (branchId.HasValue)
            {
                var branchAccess = HttpContext?.RequestServices?.GetService(typeof(IBranchAccessService)) as IBranchAccessService;
                if (branchAccess != null)
                {
                    var actor = TenantUserResolver.GetUserId(User);
                    if (!await branchAccess.IsBranchAllowedAsync(authTenant, actor, branchId.Value, ct))
                        return (Forbid(), Guid.Empty);
                }
            }
            return (null, authTenant);
        }
        if (requestedTenantId == Guid.Empty)
            return (BadRequest("TenantId é obrigatório."), Guid.Empty);
        return (null, requestedTenantId);
    }

    private readonly AppDbContext _context;
    private readonly FinancialBudgetEngineService _engineService;

    public FinancialBudgetController(AppDbContext context, FinancialBudgetEngineService engineService)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _engineService = engineService ?? throw new ArgumentNullException(nameof(engineService));
    }

    /// <summary>
    /// POST /api/v1/branches/{branchId}/financial/budgets
    /// Cria um novo Orçamento e a sua Revisão Inicial #1 (DRAFT)
    /// </summary>
    [HttpPost("api/v1/branches/{branchId}/financial/budgets")]
    [RequirePermission(Permissions.Finance.PeriodCloseManage)]
    public async Task<IActionResult> CreateBudget(
        [FromRoute] Guid branchId,
        [FromBody] CreateBudgetRequestDto dto,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, _) = await ResolveAndValidateScopeAsync(dto.TenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        if (dto == null) return BadRequest("Request payload is required.");

        var existingBudget = await _context.Set<FinancialBudget>()
            .AnyAsync(b => b.TenantId == dto.TenantId && b.BranchId == branchId && b.FiscalYear == dto.FiscalYear, cancellationToken);

        if (existingBudget)
        {
            return Conflict($"Already exists a budget for Branch '{branchId}' and FiscalYear '{dto.FiscalYear}'.");
        }

        var budget = new FinancialBudget
        {
            Id = Guid.NewGuid(),
            TenantId = dto.TenantId,
            BranchId = branchId,
            FiscalYear = dto.FiscalYear,
            Title = dto.Title,
            Description = dto.Description,
            Status = BudgetStatus.DRAFT,
            Version = Guid.NewGuid().ToByteArray()
        };

        var initialRevision = new FinancialBudgetRevision
        {
            Id = Guid.NewGuid(),
            TenantId = dto.TenantId,
            BudgetId = budget.Id,
            RevisionNumber = 1,
            Title = "Revisão Inicial Orçamento " + dto.FiscalYear,
            Status = BudgetStatus.DRAFT,
            IsActive = false
        };

        if (dto.Lines != null)
        {
            foreach (var lineDto in dto.Lines)
            {
                initialRevision.Lines.Add(new FinancialBudgetLine
                {
                    Id = Guid.NewGuid(),
                    TenantId = dto.TenantId,
                    RevisionId = initialRevision.Id,
                    Month = lineDto.Month,
                    AccountId = lineDto.AccountId,
                    CostCenterId = lineDto.CostCenterId,
                    BudgetedAmount = lineDto.BudgetedAmount
                });
            }
        }

        budget.Revisions.Add(initialRevision);
        _context.Set<FinancialBudget>().Add(budget);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetBudgetById), new { branchId = branchId, budgetId = budget.Id }, MapToResponseDto(budget, initialRevision));
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/financial/budgets
    /// Lista orçamentos da filial
    /// </summary>
    [HttpGet("api/v1/branches/{branchId}/financial/budgets")]
    [RequirePermission(Permissions.Finance.DashboardView)]
    public async Task<IActionResult> ListBranchBudgets(
        [FromRoute] Guid branchId,
        [FromQuery] Guid tenantId,
        [FromQuery] int? fiscalYear,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        var query = _context.Set<FinancialBudget>()
            .Include(b => b.Revisions)
            .ThenInclude(r => r.Lines)
            .Where(b => b.TenantId == tenantId && b.BranchId == branchId);

        if (fiscalYear.HasValue)
            query = query.Where(b => b.FiscalYear == fiscalYear.Value);

        var budgets = await query.ToListAsync(cancellationToken);
        var result = budgets.Select(b => MapToResponseDto(b, b.Revisions.FirstOrDefault(r => r.IsActive) ?? b.Revisions.OrderByDescending(r => r.RevisionNumber).FirstOrDefault())).ToList();
        
        return Ok(result);
    }

    /// <summary>
    /// GET /api/v1/financial/budgets/corporate
    /// Consulta orçamentos corporativos consolidados (BranchId = null) - Protegido por RBAC
    /// </summary>
    [HttpGet("api/v1/financial/budgets/corporate")]
    [RequirePermission(Permissions.Finance.DashboardView)]

    public async Task<IActionResult> ListCorporateBudgets(
        [FromQuery] Guid tenantId,
        [FromQuery] int? fiscalYear,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        var query = _context.Set<FinancialBudget>()
            .Include(b => b.Revisions)
            .ThenInclude(r => r.Lines)
            .Where(b => b.TenantId == tenantId && b.BranchId == null);

        if (fiscalYear.HasValue)
            query = query.Where(b => b.FiscalYear == fiscalYear.Value);

        var budgets = await query.ToListAsync(cancellationToken);
        var result = budgets.Select(b => MapToResponseDto(b, b.Revisions.FirstOrDefault(r => r.IsActive) ?? b.Revisions.OrderByDescending(r => r.RevisionNumber).FirstOrDefault())).ToList();
        
        return Ok(result);
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/financial/budgets/{budgetId}
    /// Detalhes do orçamento
    /// </summary>
    [HttpGet("api/v1/branches/{branchId}/financial/budgets/{budgetId}")]
    [RequirePermission(Permissions.Finance.DashboardView)]
    public async Task<IActionResult> GetBudgetById(
        [FromRoute] Guid branchId,
        [FromRoute] Guid budgetId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        var budget = await _context.Set<FinancialBudget>()
            .Include(b => b.Revisions)
            .ThenInclude(r => r.Lines)
            .FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Id == budgetId && (b.BranchId == branchId || b.BranchId == null), cancellationToken);

        if (budget == null) return NotFound($"Budget '{budgetId}' not found.");

        var activeOrLatestRev = budget.Revisions.FirstOrDefault(r => r.IsActive) ?? budget.Revisions.OrderByDescending(r => r.RevisionNumber).FirstOrDefault();
        return Ok(MapToResponseDto(budget, activeOrLatestRev));
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/financial/budgets/{budgetId}/vs-actual
    /// Comparativo real-time Budget vs Actual
    /// </summary>
    [HttpGet("api/v1/branches/{branchId}/financial/budgets/{budgetId}/vs-actual")]
    [RequirePermission(Permissions.Finance.DashboardView)]
    public async Task<IActionResult> GetBudgetVsActual(
        [FromRoute] Guid branchId,
        [FromRoute] Guid budgetId,
        [FromQuery] Guid tenantId,
        [FromQuery] int fiscalYear,
        [FromQuery] int? month,
        [FromQuery] Guid? accountId,
        [FromQuery] Guid? costCenterId,
        [FromQuery] EvaluationBasis basis = EvaluationBasis.ACCRUED,
        CancellationToken cancellationToken = default)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        var requestDto = new BudgetCalculationRequestDto(
            tenantId,
            branchId,
            fiscalYear,
            month,
            accountId,
            costCenterId,
            basis
        );

        try
        {
            var result = await _engineService.CalculateBudgetvsActualAsync(requestDto, cancellationToken);
            return Ok(result);
        }
        catch (BudgetActiveRevisionAmbiguityException ex)
        {
            return UnprocessableEntity(new { error = ex.Message, conflictingRevisions = ex.ConflictingRevisionIds });
        }
    }

    /// <summary>
    /// POST /api/v1/branches/{branchId}/financial/budgets/{budgetId}/revisions/{revisionId}/submit
    /// Submete a revisão para alçada de aprovação em transação atômica
    /// </summary>
    [HttpPost("api/v1/branches/{branchId}/financial/budgets/{budgetId}/revisions/{revisionId}/submit")]
    [RequirePermission(Permissions.Finance.PeriodCloseManage)]
    public async Task<IActionResult> SubmitRevision(
        [FromRoute] Guid branchId,
        [FromRoute] Guid budgetId,
        [FromRoute] Guid revisionId,
        [FromBody] SubmitRevisionRequestDto dto,
        CancellationToken cancellationToken)
    {
        var revision = await _context.Set<FinancialBudgetRevision>()
            .Include(r => r.Budget)
            .FirstOrDefaultAsync(r => r.Id == revisionId && r.BudgetId == budgetId, cancellationToken);

        if (revision == null) return NotFound($"Revision '{revisionId}' not found.");
        if (revision.Status != BudgetStatus.DRAFT) return BadRequest($"Revision '{revisionId}' is not in DRAFT status.");

        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            revision.Status = BudgetStatus.SUBMITTED;

            var approvalRequest = new FinancialApprovalRequest
            {
                Id = Guid.NewGuid(),
                TenantId = revision.TenantId,
                BranchId = branchId,
                OperationType = ApprovalOperationType.BUDGET_REVISION_ACTIVATION,
                SourceEntityType = "FinancialBudgetRevision",
                SourceEntityId = revision.Id.ToString(),
                RequestedByUserId = Guid.NewGuid().ToString(),
                Reason = dto.Justification ?? "Submissão de revisão orçamentária para aprovação",
                Status = FinancialApprovalRequestStatus.PENDING,
                RequestedAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
            };

            _context.Set<FinancialApprovalRequest>().Add(approvalRequest);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Ok(new { message = "Revision submitted for approval successfully", approvalRequestId = approvalRequest.Id });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return StatusCode(500, new { error = "Failed to submit revision. Rollback executed.", details = ex.Message });
        }
    }

    private static BudgetResponseDto MapToResponseDto(FinancialBudget budget, FinancialBudgetRevision? activeRev)
    {
        return new BudgetResponseDto(
            budget.Id,
            budget.TenantId,
            budget.BranchId,
            budget.FiscalYear,
            budget.Title,
            budget.Description,
            BudgetNature.EXPENSE,
            budget.Status,
            budget.Version,
            budget.CreatedAt,
            activeRev != null ? new BudgetRevisionResponseDto(
                activeRev.Id,
                activeRev.BudgetId,
                activeRev.RevisionNumber,
                activeRev.Title,
                activeRev.ChangeReason,
                activeRev.Status,
                activeRev.IsActive,
                null,
                activeRev.CreatedAt,
                activeRev.ApprovedAt,
                activeRev.Lines.Select(l => new BudgetLineResponseDto(l.Id, l.Month, l.AccountId ?? Guid.Empty, l.CostCenterId, l.BudgetedAmount)).ToList()
            ) : null
        );
    }
}
