using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.FinancialPeriod;
using OticaSaas.Application.Services.FinancialPeriod.Dtos;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/financial/period-close")]
public sealed class FinancialPeriodCloseController : ControllerBase
{
    private readonly FinancialPeriodCloseService _periodCloseService;
    private readonly BranchScopeResolver _branchScopeResolver;
    private readonly ILogger<FinancialPeriodCloseController> _logger;

    public FinancialPeriodCloseController(
        FinancialPeriodCloseService periodCloseService,
        BranchScopeResolver branchScopeResolver,
        ILogger<FinancialPeriodCloseController> logger)
    {
        _periodCloseService = periodCloseService;
        _branchScopeResolver = branchScopeResolver;
        _logger = logger;
    }

    #region Helper: Scope & Permission Check
    private async Task<(Guid TenantId, Guid BranchId, string UserId, IActionResult? ErrorResult)> ValidateScopeAndPermissionAsync(
        Guid? branchId,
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
                return (tenantId, Guid.Empty, userId, Forbid());
            }
        }

        var scopeContext = await _branchScopeResolver.ResolveAsync(tenantId, TenantUserResolver.GetUserId(User), Request.Headers, cancellationToken);
        Guid effectiveBranchId = branchId ?? scopeContext.LocalBranchId ?? Guid.Empty;

        if (scopeContext.Mode == BranchScopeMode.Local && scopeContext.LocalBranchId.HasValue)
        {
            if (branchId.HasValue && branchId.Value != scopeContext.LocalBranchId.Value)
            {
                return (tenantId, Guid.Empty, userId, Forbid("Acesso negado para a filial solicitada."));
            }
            effectiveBranchId = scopeContext.LocalBranchId.Value;
        }

        return (tenantId, effectiveBranchId, userId, null);
    }
    #endregion

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus(
        [FromQuery] Guid? branchId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        var (tenantId, effectiveBranchId, _, error) = await ValidateScopeAndPermissionAsync(branchId, "financial.period.read", cancellationToken);
        if (error != null) return error;

        var result = await _periodCloseService.GetPeriodStatusAsync(tenantId, effectiveBranchId, year, month, cancellationToken);
        return Ok(result);
    }

    [HttpPost("pre-check")]
    public async Task<IActionResult> RunPreCheck(
        [FromQuery] Guid? branchId,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken)
    {
        var (tenantId, effectiveBranchId, userId, error) = await ValidateScopeAndPermissionAsync(branchId, "financial.period.close", cancellationToken);
        if (error != null) return error;

        var result = await _periodCloseService.RunPreCheckAsync(tenantId, effectiveBranchId, year, month, userId, cancellationToken);
        return Ok(result);
    }

    public sealed record JustifyRequestDto(Guid ValidationItemId, string Justification);

    [HttpPost("justify")]
    public async Task<IActionResult> JustifyWarning(
        [FromBody] JustifyRequestDto request,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User).ToString();

        var result = await _periodCloseService.AcknowledgeWarningAsync(request.ValidationItemId, request.Justification, userId, cancellationToken);
        return Ok(result);
    }

    public sealed record ClosePeriodRequestDto(Guid PeriodCloseId);

    [HttpPost("close")]
    public async Task<IActionResult> ClosePeriod(
        [FromBody] ClosePeriodRequestDto request,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User).ToString();

        var snapshot = await _periodCloseService.ClosePeriodAsync(request.PeriodCloseId, userId, cancellationToken);
        return Ok(snapshot);
    }

    public sealed record ReopenPeriodRequestDto(Guid PeriodCloseId, string Reason);

    [HttpPost("reopen")]
    public async Task<IActionResult> ReopenPeriod(
        [FromBody] ReopenPeriodRequestDto request,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User).ToString();

        // RBAC validation specifically for Reopen Alçada
        var evaluator = HttpContext.RequestServices.GetService<PermissionEvaluator>();
        if (evaluator != null)
        {
            var decision = await evaluator.EvaluateAsync(tenantId, TenantUserResolver.GetUserId(User), "financial.period.reopen", cancellationToken);
            if (!decision.Allowed)
            {
                return Forbid("Apenas gestores com permissão de alçada podem reabrir competências encerradas.");
            }
        }

        var result = await _periodCloseService.ReopenPeriodAsync(request.PeriodCloseId, request.Reason, userId, cancellationToken);
        return Ok(result);
    }
}
