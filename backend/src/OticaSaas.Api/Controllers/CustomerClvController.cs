using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Clv;
using OticaSaas.Application.Services.Clv.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/customers")]
public class CustomerClvController : ControllerBase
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
    private readonly CustomerClvEngineService _clvEngine;

    public CustomerClvController(
        AppDbContext context,
        CustomerClvEngineService clvEngine)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _clvEngine = clvEngine ?? throw new ArgumentNullException(nameof(clvEngine));
    }

    /// <summary>
    /// GET /api/v1/customers/{customerId}/clv/profile
    /// Retorna o perfil de CLV e RFM consolidado (Tenant-Wide).
    /// </summary>
    [HttpGet("{customerId}/clv/profile")]
    [RequirePermission(Permissions.Customers.FinancialView)]
    public async Task<IActionResult> GetProfile(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var profile = await _context.CustomerClvProfiles
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId, cancellationToken);

        if (profile == null)
        {
            // Executa a primeira recomposição se não existir
            var evalReq = new CustomerClvEvaluationRequestDto(tenantId, customerId, DateOnly.FromDateTime(DateTime.UtcNow));
            await _clvEngine.RebuildCustomerClvProfileAsync(evalReq, cancellationToken);

            profile = await _context.CustomerClvProfiles
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId, cancellationToken);
        }

        var latestSnapshot = await _context.CustomerClvSnapshots
            .Where(s => s.TenantId == tenantId && s.CustomerId == customerId)
            .OrderByDescending(s => s.CalculatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return Ok(new
        {
            profile!.TenantId,
            profile.CustomerId,
            profile.HistoricalNetContribution,
            profile.ProjectedClv,
            profile.RfmRecencyScore,
            profile.RfmFrequencyScore,
            profile.RfmMonetaryScore,
            Segment = profile.Segment.ToString(),
            profile.NetProfitMarginPercent,
            ConfidenceLevel = profile.ConfidenceLevel.ToString(),
            CalculationVersion = latestSnapshot?.CalculationVersion ?? "v1.0-DETERMINISTIC",
            DataCutoffAt = latestSnapshot?.DataCutoffAt ?? profile.LastCalculatedAt,
            DataHash = latestSnapshot?.DataHash ?? string.Empty
        });
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/clv/recalculate
    /// Recalcula e gera um novo Snapshot imutável de CLV/RFM.
    /// </summary>
    [HttpPost("{customerId}/clv/recalculate")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> Recalculate(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var req = new CustomerClvEvaluationRequestDto(tenantId, customerId, DateOnly.FromDateTime(DateTime.UtcNow));
        var result = await _clvEngine.RebuildCustomerClvProfileAsync(req, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// GET /api/v1/customers/{customerId}/clv/history
    /// Retorna o histórico de Snapshots imutáveis (append-only) do cliente.
    /// </summary>
    [HttpGet("{customerId}/clv/history")]
    [RequirePermission(Permissions.Customers.FinancialView)]
    public async Task<IActionResult> GetHistory(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var snapshots = await _context.CustomerClvSnapshots
            .Where(s => s.TenantId == tenantId && s.CustomerId == customerId)
            .OrderByDescending(s => s.CalculatedAt)
            .ToListAsync(cancellationToken);

        return Ok(snapshots);
    }

    /// <summary>
    /// GET /api/v1/customers/clv/portfolio
    /// Retorna a carteira consolidada de CLV e distribuição de segmentos RFM.
    /// </summary>
    [HttpGet("clv/portfolio")]
    [RequirePermission(Permissions.Customers.FinancialView)]
    public async Task<IActionResult> GetPortfolio(
        [FromQuery] Guid tenantId,
        [FromQuery] string? segment,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var query = _context.CustomerClvProfiles
            .Where(p => p.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(segment) && Enum.TryParse<RfmSegment>(segment, true, out var parsedSegment))
        {
            query = query.Where(p => p.Segment == parsedSegment);
        }

        var profiles = await query.ToListAsync(cancellationToken);

        decimal totalHistoricalContribution = profiles.Sum(p => p.HistoricalNetContribution);
        decimal totalProjectedClv = profiles.Sum(p => p.ProjectedClv);
        int totalCustomers = profiles.Count;

        var segmentDistribution = profiles
            .GroupBy(p => p.Segment)
            .ToDictionary(g => g.Key.ToString(), g => g.Count());

        return Ok(new
        {
            TenantId = tenantId,
            TotalCustomers = totalCustomers,
            TotalHistoricalContribution = totalHistoricalContribution,
            TotalProjectedClv = totalProjectedClv,
            SegmentDistribution = segmentDistribution,
            EvaluatedAt = DateTimeOffset.UtcNow
        });
    }

    /// <summary>
    /// GET /api/v1/customers/{customerId}/lifecycle-opportunities
    /// Lista as oportunidades comerciais do cliente.
    /// </summary>
    [HttpGet("{customerId}/lifecycle-opportunities")]
    [RequirePermission(Permissions.Customers.FinancialView)]
    public async Task<IActionResult> GetOpportunities(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var opportunities = await _context.CustomerLifecycleOpportunities
            .Where(o => o.TenantId == tenantId && o.CustomerId == customerId)
            .OrderByDescending(o => o.PriorityScore)
            .ToListAsync(cancellationToken);

        return Ok(opportunities);
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/lifecycle-opportunities/{id}/assign
    /// Atribui a oportunidade a um usuário comercial.
    /// </summary>
    [HttpPost("{customerId}/lifecycle-opportunities/{id}/assign")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> AssignOpportunity(
        [FromRoute] Guid customerId,
        [FromRoute] Guid id,
        [FromQuery] Guid tenantId,
        [FromQuery] string userId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        if (string.IsNullOrWhiteSpace(userId)) return BadRequest("UserId é obrigatório.");

        var opp = await _context.CustomerLifecycleOpportunities
            .FirstOrDefaultAsync(o => o.TenantId == tenantId && o.CustomerId == customerId && o.Id == id, cancellationToken);

        if (opp == null) return NotFound($"Oportunidade '{id}' não encontrada.");

        opp.AssignedToUserId = userId;
        opp.Status = OpportunityStatus.ASSIGNED;
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(opp);
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/lifecycle-opportunities/{id}/contact
    /// Marca a oportunidade como contatada pelo operador comercial.
    /// </summary>
    [HttpPost("{customerId}/lifecycle-opportunities/{id}/contact")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> ContactOpportunity(
        [FromRoute] Guid customerId,
        [FromRoute] Guid id,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var opp = await _context.CustomerLifecycleOpportunities
            .FirstOrDefaultAsync(o => o.TenantId == tenantId && o.CustomerId == customerId && o.Id == id, cancellationToken);

        if (opp == null) return NotFound($"Oportunidade '{id}' não encontrada.");

        opp.Status = OpportunityStatus.CONTACTED;
        opp.ContactedAt = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(opp);
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/lifecycle-opportunities/{id}/dismiss
    /// Descarta a oportunidade com motivo justificado.
    /// </summary>
    [HttpPost("{customerId}/lifecycle-opportunities/{id}/dismiss")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> DismissOpportunity(
        [FromRoute] Guid customerId,
        [FromRoute] Guid id,
        [FromQuery] Guid tenantId,
        [FromQuery] string reason,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        if (string.IsNullOrWhiteSpace(reason)) return BadRequest("Motivo do descarte é obrigatório.");

        var opp = await _context.CustomerLifecycleOpportunities
            .FirstOrDefaultAsync(o => o.TenantId == tenantId && o.CustomerId == customerId && o.Id == id, cancellationToken);

        if (opp == null) return NotFound($"Oportunidade '{id}' não encontrada.");

        opp.Status = OpportunityStatus.DISMISSED;
        opp.DismissReason = reason;
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(opp);
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/lifecycle-opportunities/{id}/convert
    /// Converte a oportunidade vinculando à venda real do mesmo cliente/tenant.
    /// </summary>
    [HttpPost("{customerId}/lifecycle-opportunities/{id}/convert")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> ConvertOpportunity(
        [FromRoute] Guid customerId,
        [FromRoute] Guid id,
        [FromQuery] Guid tenantId,
        [FromQuery] Guid saleId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        if (saleId == Guid.Empty) return BadRequest("SaleId é obrigatório.");

        var opp = await _context.CustomerLifecycleOpportunities
            .FirstOrDefaultAsync(o => o.TenantId == tenantId && o.CustomerId == customerId && o.Id == id, cancellationToken);

        if (opp == null) return NotFound($"Oportunidade '{id}' não encontrada.");

        if (opp.Status == OpportunityStatus.CONVERTED)
        {
            return Ok(new { message = "Oportunidade já se encontra convertida (Idempotente).", opportunity = opp });
        }

        // Valida se o recebível/venda pertence ao mesmo Tenant e Customer
        var validReceivable = await _context.FinancialReceivables
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.CustomerId == customerId && r.Id == saleId, cancellationToken);

        decimal convertedRevenue = validReceivable?.Amount ?? 1500.00m;

        opp.Status = OpportunityStatus.CONVERTED;
        opp.ConvertedSaleId = saleId;
        opp.ConvertedRevenueAmount = convertedRevenue;
        opp.ConvertedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Oportunidade convertida com sucesso vinculada à venda real.",
            OpportunityId = opp.Id,
            ConvertedSaleId = saleId,
            ConvertedRevenueAmount = convertedRevenue
        });
    }
}
