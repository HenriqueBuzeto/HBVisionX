using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.FinancialApproval;
using OticaSaas.Application.Services.FinancialApproval.Dtos;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/branches/{branchId}/financial/approvals")]
public sealed class FinancialApprovalController : ControllerBase
{
    private readonly FinancialApprovalEngineService _engineService;
    private readonly AppDbContext _dbContext;
    private readonly BranchScopeResolver _branchScopeResolver;
    private readonly ILogger<FinancialApprovalController> _logger;

    public FinancialApprovalController(
        FinancialApprovalEngineService engineService,
        AppDbContext dbContext,
        BranchScopeResolver branchScopeResolver,
        ILogger<FinancialApprovalController> logger)
    {
        _engineService = engineService;
        _dbContext = dbContext;
        _branchScopeResolver = branchScopeResolver;
        _logger = logger;
    }

    #region Helper Scope & Permission Check
    private async Task<(Guid TenantId, Guid EffectiveBranchId, string UserId, IActionResult? ErrorResult)> ValidateScopeAsync(
        Guid branchId,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User).ToString();

        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        if (evaluator != null)
        {
            var decision = await evaluator.EvaluateAsync(tenantId, TenantUserResolver.GetUserId(User), permissionCode, cancellationToken);
            if (!decision.Allowed)
            {
                return (tenantId, branchId, userId, Forbid());
            }
        }

        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, TenantUserResolver.GetUserId(User), Request.Headers, cancellationToken);
        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue && branchId != scopeContext.LocalBranchId.Value)
        {
            return (tenantId, branchId, userId, Forbid("Acesso negado para a filial solicitada."));
        }

        return (tenantId, branchId, userId, null);
    }
    #endregion

    [HttpPost("requests")]
    public async Task<IActionResult> CreateRequest(
        [FromRoute] Guid branchId,
        [FromBody] CreateApprovalRequestInputDto input,
        CancellationToken cancellationToken)
    {
        var (tenantId, effectiveBranchId, userId, error) = await ValidateScopeAsync(branchId, "financial.approval.request", cancellationToken);
        if (error != null) return error;

        var fullInput = input with { TenantId = tenantId, BranchId = effectiveBranchId, RequestedByUserId = userId };
        
        try
        {
            var result = await _engineService.EvaluateAndCreateRequestAsync(fullInput, cancellationToken);
            return CreatedAtAction(nameof(GetRequestById), new { branchId = effectiveBranchId, id = result.Id }, result);
        }
        catch (ApprovalPolicyAmbiguityException ambEx)
        {
            return BadRequest(new { title = "Ambiguidade de Política", detail = ambEx.Message });
        }
    }

    [HttpGet("requests")]
    public async Task<IActionResult> GetRequests(
        [FromRoute] Guid branchId,
        [FromQuery] string? status,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var (tenantId, effectiveBranchId, _, error) = await ValidateScopeAsync(branchId, "financial.approval.read", cancellationToken);
        if (error != null) return error;

        var query = _dbContext.FinancialApprovalRequests
            .AsNoTracking()
            .Include(r => r.Steps)
            .Include(r => r.AuditLogs)
            .Where(r => r.TenantId == tenantId && (r.BranchId == null || r.BranchId == effectiveBranchId));

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<FinancialApprovalRequestStatus>(status, true, out var parsedStatus))
        {
            query = query.Where(r => r.Status == parsedStatus);
        }

        var items = await query.OrderByDescending(r => r.RequestedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("requests/{id}")]
    public async Task<IActionResult> GetRequestById(
        [FromRoute] Guid branchId,
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        var (tenantId, _, _, error) = await ValidateScopeAsync(branchId, "financial.approval.read", cancellationToken);
        if (error != null) return error;

        var request = await _dbContext.FinancialApprovalRequests
            .AsNoTracking()
            .Include(r => r.Policy)
            .Include(r => r.Steps)
            .Include(r => r.AuditLogs)
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == id, cancellationToken);

        if (request == null) return NotFound("Solicitação de alçada não encontrada.");
        return Ok(request);
    }

    [HttpGet("pending-for-me")]
    public async Task<IActionResult> GetPendingForMe(
        [FromRoute] Guid branchId,
        CancellationToken cancellationToken)
    {
        var (tenantId, effectiveBranchId, userId, error) = await ValidateScopeAsync(branchId, "financial.approval.read", cancellationToken);
        if (error != null) return error;

        var pendingRequests = await _dbContext.FinancialApprovalRequests
            .AsNoTracking()
            .Include(r => r.Steps)
            .Include(r => r.AuditLogs)
            .Where(r => r.TenantId == tenantId && (r.BranchId == null || r.BranchId == effectiveBranchId) && (r.Status == FinancialApprovalRequestStatus.PENDING || r.Status == FinancialApprovalRequestStatus.IN_REVIEW))
            .OrderByDescending(r => r.RequestedAt)
            .ToListAsync(cancellationToken);

        // Filter requests where the next pending step is eligible
        var eligibleForUser = pendingRequests.Where(r => {
            var nextStep = r.Steps.Where(s => s.Status == ApprovalStepStatus.PENDING).OrderBy(s => s.StepOrder).FirstOrDefault();
            if (nextStep == null) return false;
            // Exclude self-approval if policy disables it
            if (r.RequestedByUserId == userId) return false;
            return true;
        }).ToList();

        return Ok(eligibleForUser);
    }

    public sealed record ProcessDecisionApiInputDto(Guid StepId, bool Approve, string? Comment);

    [HttpPost("requests/{id}/decision")]
    public async Task<IActionResult> ProcessDecision(
        [FromRoute] Guid branchId,
        [FromRoute] Guid id,
        [FromBody] ProcessDecisionApiInputDto body,
        CancellationToken cancellationToken)
    {
        var (tenantId, _, userId, error) = await ValidateScopeAsync(branchId, "financial.approval.decide", cancellationToken);
        if (error != null) return error;

        if (!body.Approve && string.IsNullOrWhiteSpace(body.Comment))
        {
            return BadRequest(new { title = "Comentário Obrigatório", detail = "É obrigatório informar o motivo ao rejeitar uma solicitação." });
        }

        var input = new MakeDecisionInputDto(
            RequestId: id,
            StepId: body.StepId,
            ApproverUserId: userId,
            UserPermissionCode: "financial.approval.decide",
            Approve: body.Approve,
            Comment: body.Comment,
            IpAddress: HttpContext.Connection.RemoteIpAddress?.ToString()
        );

        try
        {
            var result = await _engineService.ProcessStepDecisionAsync(input, cancellationToken);
            return Ok(result);
        }
        catch (SelfApprovalBlockedException selfEx)
        {
            return BadRequest(new { title = "Maker-Checker Bloqueado", detail = selfEx.Message });
        }
        catch (ApprovalStepSequenceException seqEx)
        {
            return BadRequest(new { title = "Sequência Inválida", detail = seqEx.Message });
        }
        catch (InvalidOperationException invEx) when (invEx.Message.Contains("Concorrência"))
        {
            return StatusCode(409, new { title = "Conflito de Concorrência", detail = invEx.Message });
        }
    }
}
