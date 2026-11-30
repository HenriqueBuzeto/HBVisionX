using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Pricing;
using OticaSaas.Application.Services.Pricing.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/branches/{branchId}/pricing")]
public class CommercialPricingController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly PricingEngineService _pricingEngine;

    public CommercialPricingController(
        AppDbContext context,
        PricingEngineService pricingEngine)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _pricingEngine = pricingEngine ?? throw new ArgumentNullException(nameof(pricingEngine));
    }

    /// <summary>
    /// POST /api/v1/branches/{branchId}/pricing/simulate
    /// Simula em memória (Efêmera) a condição comercial, calculando a Margem Projetada sem alterar o banco de dados.
    /// </summary>
    [HttpPost("simulate")]
    [RequirePermission(Permissions.Sales.CostView)]
    public async Task<IActionResult> SimulatePrice(
        [FromRoute] Guid branchId,
        [FromQuery] Guid tenantId,
        [FromBody] PricingSimulationRequestDto req,
        CancellationToken cancellationToken)
    {
        var authenticatedTenant = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (tenantId != Guid.Empty && tenantId != authenticatedTenant) return Forbid();
        tenantId = authenticatedTenant;
        var actor = TenantUserResolver.GetUserId(User);
        if (!await HttpContext.RequestServices.GetRequiredService<IBranchAccessService>()
            .IsBranchAllowedAsync(tenantId, actor, branchId, cancellationToken)) return Forbid();
        if (req == null) return BadRequest("Payload de simulação é obrigatório.");

        var reqWithContext = req with { TenantId = tenantId, BranchId = branchId };
        var result = await _pricingEngine.SimulatePriceAndDiscountAsync(reqWithContext, cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/pricing/policy/effective
    /// Retorna a política comercial ativa e a revisão de margem mínima aplicável.
    /// </summary>
    [HttpGet("policy/effective")]
    [RequirePermission(Permissions.Sales.CostView)]
    public async Task<IActionResult> GetEffectivePolicy(
        [FromRoute] Guid branchId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var authenticatedTenant = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (tenantId != Guid.Empty && tenantId != authenticatedTenant) return Forbid();
        tenantId = authenticatedTenant;
        var actor = TenantUserResolver.GetUserId(User);
        if (!await HttpContext.RequestServices.GetRequiredService<IBranchAccessService>()
            .IsBranchAllowedAsync(tenantId, actor, branchId, cancellationToken)) return Forbid();

        var policy = await _context.CommercialPricingPolicies
            .Include(p => p.Revisions)
            .Include(p => p.ProductRules)
            .Where(p => p.TenantId == tenantId && (p.BranchId == null || p.BranchId == branchId) && p.IsActive)
            .OrderByDescending(p => p.Priority)
            .FirstOrDefaultAsync(cancellationToken);

        if (policy == null)
        {
            return Ok(new
            {
                TenantId = tenantId,
                BranchId = branchId,
                PolicyName = "Política Padrão ERP (Fallback)",
                Scope = PricingScope.TENANT.ToString(),
                Priority = 0,
                MinimumContributionPercent = 20.00m,
                MaximumAutomaticDiscountPercent = 15.00m,
                AllowBelowCost = false,
                RequiresApprovalBelowMargin = true
            });
        }

        var latestRevision = policy.Revisions.OrderByDescending(r => r.EffectiveFrom).FirstOrDefault();

        return Ok(new
        {
            policy.TenantId,
            policy.BranchId,
            policy.PolicyName,
            policy.PolicyVersion,
            Scope = policy.Scope.ToString(),
            policy.Priority,
            policy.MinimumContributionPercent,
            policy.MaximumAutomaticDiscountPercent,
            policy.AllowBelowCost,
            policy.RequiresApprovalBelowMargin,
            LatestRevisionVersion = latestRevision?.RevisionVersion ?? "1.0",
            EffectiveFrom = latestRevision?.EffectiveFrom ?? policy.CreatedAt
        });
    }

    /// <summary>
    /// POST /api/v1/branches/{branchId}/pricing/discount-exceptions/submit-for-approval
    /// Submete a solicitação de exceção de desconto para a Governança de Alçadas revalidando o InputHash.
    /// </summary>
    [HttpPost("discount-exceptions/submit-for-approval")]
    [RequirePermission(Permissions.Sales.DiscountApply)]
    public async Task<IActionResult> SubmitDiscountExceptionForApproval(
        [FromRoute] Guid branchId,
        [FromQuery] Guid tenantId,
        [FromBody] PricingSimulationRequestDto req,
        CancellationToken cancellationToken)
    {
        var authenticatedTenant = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (tenantId != Guid.Empty && tenantId != authenticatedTenant) return Forbid();
        tenantId = authenticatedTenant;
        var actor = TenantUserResolver.GetUserId(User);
        if (!await HttpContext.RequestServices.GetRequiredService<IBranchAccessService>()
            .IsBranchAllowedAsync(tenantId, actor, branchId, cancellationToken)) return Forbid();
        if (req == null) return BadRequest("Payload é obrigatório.");

        var reqWithContext = req with { TenantId = tenantId, BranchId = branchId };
        var simResult = await _pricingEngine.SimulatePriceAndDiscountAsync(reqWithContext, cancellationToken);

        if (simResult.Decision == PricingDecision.APPROVED)
        {
            return UnprocessableEntity("A condição comercial informada está dentro dos limites da política e não exige aprovação de alçada.");
        }

        // Submete a solicitação de aprovação na Governança
        var approvalRequest = new FinancialApprovalRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SourceEntityType = "PRICING_DISCOUNT_EXCEPTION",
            SourceEntityId = (req.SaleDraftId ?? Guid.NewGuid()).ToString(),
            RequestedAmount = simResult.TotalDiscountAmount,
            Status = FinancialApprovalRequestStatus.PENDING,
            RequestedByUserId = actor.ToString(),
            Reason = "Solicitação de exceção de desconto comercial no PDV.",
            RequestedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
        };

        _context.Set<FinancialApprovalRequest>().Add(approvalRequest);

        // Congela o Snapshot Auditável de Decisão
        var snapshot = await _pricingEngine.BuildPricingDecisionSnapshotAsync(
            simResult, PricingSnapshotType.APPROVAL_REQUESTED, approvalRequest.Id, cancellationToken);

        return Ok(new
        {
            Message = "Exceção de desconto submetida para a Governança de Alçadas com sucesso.",
            ApprovalRequestId = approvalRequest.Id,
            PricingDecisionSnapshotId = snapshot.Id,
            InputHash = simResult.InputHash,
            Decision = simResult.Decision.ToString(),
            ReasonCodes = simResult.ReasonCodes.Select(r => r.ToString())
        });
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/pricing/decisions/{saleDraftId}
    /// Retorna o histórico de snapshots de decisão comercial do rascunho de venda.
    /// </summary>
    [HttpGet("decisions/{saleDraftId}")]
    [RequirePermission(Permissions.Sales.CostView)]
    public async Task<IActionResult> GetDraftDecisions(
        [FromRoute] Guid branchId,
        [FromRoute] Guid saleDraftId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var authenticatedTenant = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (tenantId != Guid.Empty && tenantId != authenticatedTenant) return Forbid();
        tenantId = authenticatedTenant;
        var actor = TenantUserResolver.GetUserId(User);
        if (!await HttpContext.RequestServices.GetRequiredService<IBranchAccessService>()
            .IsBranchAllowedAsync(tenantId, actor, branchId, cancellationToken)) return Forbid();

        if (!await _context.Sales.AnyAsync(s => s.Id == saleDraftId && s.TenantId == tenantId && s.BranchId == branchId && s.DeletedAt == null, cancellationToken)) return NotFound();
        var snapshots = await _context.PricingDecisionSnapshots
            .Include(s => s.CostBasisSnapshots)
            .Where(s => s.TenantId == tenantId && s.SaleDraftId == saleDraftId)
            .OrderByDescending(s => s.EvaluatedAt)
            .ToListAsync(cancellationToken);

        return Ok(snapshots);
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/pricing/profitability/sales/{saleId}
    /// Retorna a reconciliação de rentabilidade realizada vs projetada da venda finalizada.
    /// </summary>
    [HttpGet("profitability/sales/{saleId}")]
    [RequirePermission(Permissions.Sales.CostView)]
    public async Task<IActionResult> GetSaleProfitability(
        [FromRoute] Guid branchId,
        [FromRoute] Guid saleId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var authenticatedTenant = TenantUserResolver.GetTenantId(User, Request.Headers);
        if (tenantId != Guid.Empty && tenantId != authenticatedTenant) return Forbid();
        tenantId = authenticatedTenant;
        var actor = TenantUserResolver.GetUserId(User);
        if (!await HttpContext.RequestServices.GetRequiredService<IBranchAccessService>()
            .IsBranchAllowedAsync(tenantId, actor, branchId, cancellationToken)) return Forbid();

        if (!await _context.Sales.AnyAsync(s => s.Id == saleId && s.TenantId == tenantId && s.BranchId == branchId && s.DeletedAt == null, cancellationToken)) return NotFound();
        var profit = await _context.SaleProfitabilitySnapshots
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.SaleId == saleId, cancellationToken);

        if (profit == null) return NotFound($"Reconciliação de rentabilidade não encontrada para a venda '{saleId}'.");

        return Ok(profit);
    }
}
