using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Treasury;
using OticaSaas.Application.Services.Treasury.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
public class TreasuryLiquidityController : ControllerBase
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
    private readonly TreasuryLiquidityEngineService _liquidityEngine;

    public TreasuryLiquidityController(
        AppDbContext context,
        TreasuryLiquidityEngineService liquidityEngine)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _liquidityEngine = liquidityEngine ?? throw new ArgumentNullException(nameof(liquidityEngine));
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/treasury/liquidity/position
    /// Retorna a posição consolidada atual e disponibilidade imediata da filial.
    /// </summary>
    [HttpGet("api/v1/branches/{branchId}/treasury/liquidity/position")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    public async Task<IActionResult> GetBranchPosition(
        [FromRoute] Guid branchId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var cutoffAt = DateTimeOffset.UtcNow;
        var (bankBal, cashBal, total) = await _liquidityEngine.BuildCurrentPositionAsync(tenantId, branchId, cutoffAt, cancellationToken);
        var policy = await _liquidityEngine.ResolveLiquidityPolicyAsync(tenantId, branchId, cancellationToken);

        return Ok(new
        {
            TenantId = tenantId,
            BranchId = branchId,
            CutoffAt = cutoffAt,
            BankBalance = bankBal,
            PhysicalCashBalance = cashBal,
            ImmediateAvailability = total,
            EffectiveMinimumCashTarget = policy?.MinimumCashAmount ?? 0m,
            AppliedPolicyScope = policy?.Scope.ToString() ?? "NONE"
        });
    }

    /// <summary>
    /// GET /api/v1/treasury/liquidity/corporate/position
    /// Retorna a posição consolidada corporativa (BranchId = null).
    /// </summary>
    [HttpGet("api/v1/treasury/liquidity/corporate/position")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    public async Task<IActionResult> GetCorporatePosition(
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var cutoffAt = DateTimeOffset.UtcNow;
        var (bankBal, cashBal, total) = await _liquidityEngine.BuildCurrentPositionAsync(tenantId, null, cutoffAt, cancellationToken);
        var policy = await _liquidityEngine.ResolveLiquidityPolicyAsync(tenantId, null, cancellationToken);

        return Ok(new
        {
            TenantId = tenantId,
            BranchId = (Guid?)null,
            CutoffAt = cutoffAt,
            BankBalance = bankBal,
            PhysicalCashBalance = cashBal,
            ImmediateAvailability = total,
            EffectiveMinimumCashTarget = policy?.MinimumCashAmount ?? 0m,
            AppliedPolicyScope = policy?.Scope.ToString() ?? "TENANT_CORPORATE"
        });
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/treasury/liquidity/forecast
    /// Retorna a matriz e curva temporal de liquidez por horizonte (D+1 a D+90).
    /// </summary>
    [HttpGet("api/v1/branches/{branchId}/treasury/liquidity/forecast")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    public async Task<IActionResult> GetBranchForecast(
        [FromRoute] Guid branchId,
        [FromQuery] Guid tenantId,
        [FromQuery] DateOnly? asOfDate,
        [FromQuery] int horizonDays = 30,
        CancellationToken cancellationToken = default)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        if (horizonDays <= 0 || horizonDays > 90) return UnprocessableEntity("horizonDays deve estar entre 1 e 90.");

        var startDate = asOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var req = new TreasuryLiquidityCalculationRequestDto(tenantId, branchId, startDate, horizonDays);
        var result = await _liquidityEngine.CalculateLiquidityAsync(req, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/treasury/liquidity/gaps
    /// Filtra os pontos da curva que apresentam deficit em relação à meta de caixa mínimo.
    /// </summary>
    [HttpGet("api/v1/branches/{branchId}/treasury/liquidity/gaps")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    public async Task<IActionResult> GetLiquidityGaps(
        [FromRoute] Guid branchId,
        [FromQuery] Guid tenantId,
        [FromQuery] int horizonDays = 90,
        CancellationToken cancellationToken = default)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var req = new TreasuryLiquidityCalculationRequestDto(tenantId, branchId, DateOnly.FromDateTime(DateTime.UtcNow), horizonDays);
        var res = await _liquidityEngine.CalculateLiquidityAsync(req, cancellationToken);

        var gaps = res.DailyCurve
            .Where(d => d.NetDeficitOrSurplus < 0)
            .Select(d => new
            {
                d.Date,
                d.DayIndex,
                d.Horizon,
                d.LiquidityExpected,
                TargetMinimumCash = d.TargetMinimumCash,
                DeficitAmount = Math.Abs(d.NetDeficitOrSurplus),
                d.Status
            })
            .ToList();

        return Ok(new
        {
            TenantId = tenantId,
            BranchId = branchId,
            HorizonDays = horizonDays,
            TotalGapsDetected = gaps.Count,
            FirstGapDate = gaps.FirstOrDefault()?.Date,
            Gaps = gaps
        });
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/treasury/liquidity/transfers/recommendations
    /// Retorna as recomendações táticas de transferência sugeridas.
    /// </summary>
    [HttpGet("api/v1/branches/{branchId}/treasury/liquidity/transfers/recommendations")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    public async Task<IActionResult> GetTransferRecommendations(
        [FromRoute] Guid branchId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var req = new TreasuryLiquidityCalculationRequestDto(tenantId, branchId, DateOnly.FromDateTime(DateTime.UtcNow), 30);
        var res = await _liquidityEngine.CalculateLiquidityAsync(req, cancellationToken);

        return Ok(res.Recommendations);
    }

    /// <summary>
    /// POST /api/v1/branches/{branchId}/treasury/liquidity/transfers/recommendations/{id}/submit-for-approval
    /// Transforma uma recomendação em solicitação de alçada (FinancialApprovalRequest) SEM criar movimento financeiro direto.
    /// </summary>
    [HttpPost("api/v1/branches/{branchId}/treasury/liquidity/transfers/recommendations/{id}/submit-for-approval")]
    [RequirePermission(Permissions.Finance.ReconciliationManage)]
    public async Task<IActionResult> SubmitTransferForApproval(
        [FromRoute] Guid branchId,
        [FromRoute] Guid id,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var approvalReq = new FinancialApprovalRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SourceEntityType = "TREASURY_TRANSFER_RECOMMENDATION",
            SourceEntityId = id.ToString(),
            RequestedAmount = 0m,
            Status = FinancialApprovalRequestStatus.PENDING,
            RequestedByUserId = "SYSTEM",
            Reason = "Solicitação de liberação/transferência de emergência de liquidez.",
            RequestedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
        };

        _context.Set<FinancialApprovalRequest>().Add(approvalReq);
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            Message = "Recomendação enviada para a Governança de Alçadas com sucesso. Nenhuma transferência financeira foi executada diretamente.",
            ApprovalRequestId = approvalReq.Id,
            Status = approvalReq.Status
        });
    }

    /// <summary>
    /// POST /api/v1/branches/{branchId}/treasury/liquidity/stress-test
    /// Simulação Efêmera de Estresse de Liquidez em memória (não muta banco de dados).
    /// </summary>
    [HttpPost("api/v1/branches/{branchId}/treasury/liquidity/stress-test")]
    [RequirePermission(Permissions.Finance.ReconciliationManage)]
    public async Task<IActionResult> RunStressTest(
        [FromRoute] Guid branchId,
        [FromBody] TreasuryLiquidityCalculationRequestDto dto,
        CancellationToken cancellationToken)
    {
        if (dto == null) return BadRequest("Payload é obrigatório.");
        if (dto.StressRequest == null) return UnprocessableEntity("StressRequest payload deve ser informado.");

        if (dto.StressRequest.AcquirerRetentionShockPercent < 0 || dto.StressRequest.AcquirerRetentionShockPercent > 100)
            return UnprocessableEntity("AcquirerRetentionShockPercent deve ser entre 0 e 100.");

        var res = await _liquidityEngine.CalculateLiquidityAsync(dto, cancellationToken);
        return Ok(res);
    }
}
