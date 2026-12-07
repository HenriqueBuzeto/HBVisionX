using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Collection;
using OticaSaas.Application.Services.Collection.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/collections")]
public class CollectionController : ControllerBase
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
    private readonly CollectionEngineService _collectionEngine;

    public CollectionController(
        AppDbContext context,
        CollectionEngineService collectionEngine)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _collectionEngine = collectionEngine ?? throw new ArgumentNullException(nameof(collectionEngine));
    }

    /// <summary>
    /// GET /api/v1/collections/portfolio
    /// Retorna KPIs operacionais consolidados da carteira de cobrança baseados no Aging oficial.
    /// </summary>
    [HttpGet("portfolio")]
    [RequirePermission(Permissions.Finance.ReceivablesView)]
    public async Task<IActionResult> GetPortfolio(
        [FromQuery] Guid tenantId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var query = _context.CollectionCases
            .Where(c => c.TenantId == tenantId);

        if (branchId.HasValue)
            query = query.Where(c => c.BranchId == branchId.Value);

        var cases = await query.ToListAsync(cancellationToken);

        decimal totalOutstanding = cases.Sum(c => c.TotalOutstanding);
        decimal totalOverdue = cases.Sum(c => c.TotalOverdue);
        int totalOverdueCustomers = cases.Count(c => c.TotalOverdue > 0);

        var activePromisesCount = await _context.PaymentPromises
            .CountAsync(p => p.TenantId == tenantId && p.Status == PaymentPromiseStatus.PENDING, cancellationToken);

        var brokenPromisesCount = await _context.PaymentPromises
            .CountAsync(p => p.TenantId == tenantId && p.Status == PaymentPromiseStatus.BROKEN, cancellationToken);

        var activeAgreementsCount = await _context.DebtRenegotiationAgreements
            .CountAsync(a => a.TenantId == tenantId && a.Status == DebtRenegotiationStatus.ACTIVE, cancellationToken);

        return Ok(new
        {
            TenantId = tenantId,
            BranchId = branchId,
            TotalOutstanding = totalOutstanding,
            TotalOverdue = totalOverdue,
            TotalOverdueCustomers = totalOverdueCustomers,
            ActivePromisesCount = activePromisesCount,
            BrokenPromisesCount = brokenPromisesCount,
            ActiveAgreementsCount = activeAgreementsCount,
            EvaluatedAt = DateTimeOffset.UtcNow
        });
    }

    /// <summary>
    /// GET /api/v1/collections/cases
    /// Lista os casos operacionais de cobrança.
    /// </summary>
    [HttpGet("cases")]
    [RequirePermission(Permissions.Finance.ReceivablesView)]
    public async Task<IActionResult> GetCases(
        [FromQuery] Guid tenantId,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var query = _context.CollectionCases
            .Where(c => c.TenantId == tenantId);

        if (branchId.HasValue)
            query = query.Where(c => c.BranchId == branchId.Value);

        var cases = await query
            .OrderByDescending(c => c.TotalOverdue)
            .ToListAsync(cancellationToken);

        return Ok(cases);
    }

    /// <summary>
    /// GET /api/v1/collections/cases/{caseId}
    /// Detalha um caso específico com seus títulos vinculados.
    /// </summary>
    [HttpGet("cases/{caseId}")]
    [RequirePermission(Permissions.Finance.ReceivablesView)]
    public async Task<IActionResult> GetCaseById(
        [FromRoute] Guid caseId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var caseObj = await _context.CollectionCases
            .Include(c => c.Receivables)
            .Include(c => c.Actions)
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == caseId, cancellationToken);

        if (caseObj == null) return NotFound($"CollectionCase '{caseId}' não encontrado.");

        return Ok(caseObj);
    }

    /// <summary>
    /// POST /api/v1/collections/cases/{caseId}/promises
    /// Registra uma promessa de pagamento vinculada aos títulos específicos.
    /// </summary>
    [HttpPost("cases/{caseId}/promises")]
    [RequirePermission(Permissions.Finance.ReceivablesRenegotiate)]
    public async Task<IActionResult> CreatePromise(
        [FromRoute] Guid caseId,
        [FromBody] PaymentPromiseCreateDto dto,
        CancellationToken cancellationToken)
    {
        if (dto == null) return BadRequest("Payload é obrigatório.");
        if (dto.CollectionCaseId != caseId) return BadRequest("CollectionCaseId no payload diverge da rota.");

        // Valida se os títulos pertencem ao Tenant e ao cliente do caso
        var validReceivables = await _context.FinancialReceivables
            .Where(r => r.TenantId == dto.TenantId && r.CustomerId == dto.CustomerId && dto.TargetReceivableIds.Contains(r.Id))
            .CountAsync(cancellationToken);

        if (validReceivables != dto.TargetReceivableIds.Count)
        {
            return UnprocessableEntity("Um ou mais títulos vinculados não pertencem a este cliente ou tenant.");
        }

        var promise = await _collectionEngine.CreatePaymentPromiseAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetPromiseById), new { promiseId = promise.Id, tenantId = dto.TenantId }, promise);
    }

    /// <summary>
    /// GET /api/v1/collections/promises/{promiseId}
    /// Detalha uma promessa de pagamento.
    /// </summary>
    [HttpGet("promises/{promiseId}")]
    [RequirePermission(Permissions.Finance.ReceivablesView)]
    public async Task<IActionResult> GetPromiseById(
        [FromRoute] Guid promiseId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var promise = await _context.PaymentPromises
            .Include(p => p.Receivables)
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == promiseId, cancellationToken);

        if (promise == null) return NotFound($"PaymentPromise '{promiseId}' não encontrada.");

        return Ok(promise);
    }

    /// <summary>
    /// POST /api/v1/collections/promises/{promiseId}/cancel
    /// Cancela uma promessa de pagamento respeitando estado terminal.
    /// </summary>
    [HttpPost("promises/{promiseId}/cancel")]
    [RequirePermission(Permissions.Finance.ReceivablesRenegotiate)]
    public async Task<IActionResult> CancelPromise(
        [FromRoute] Guid promiseId,
        [FromQuery] Guid tenantId,
        [FromQuery] string reason,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var promise = await _context.PaymentPromises
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == promiseId, cancellationToken);

        if (promise == null) return NotFound($"PaymentPromise '{promiseId}' não encontrada.");

        if (promise.Status is PaymentPromiseStatus.HONORED or PaymentPromiseStatus.BROKEN or PaymentPromiseStatus.CANCELLED)
        {
            return UnprocessableEntity($"Promessa em estado terminal '{promise.Status}' não pode ser cancelada.");
        }

        promise.Status = PaymentPromiseStatus.CANCELLED;
        promise.CancellationReason = reason;

        await _context.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Promessa de pagamento cancelada com sucesso.", promiseId = promise.Id });
    }

    /// <summary>
    /// POST /api/v1/collections/cases/{caseId}/renegotiations/simulate
    /// Simulação Efêmera de Renegociação sem persitir nada no banco de dados.
    /// </summary>
    [HttpPost("cases/{caseId}/renegotiations/simulate")]
    [RequirePermission(Permissions.Finance.ReceivablesRenegotiate)]
    public async Task<IActionResult> SimulateRenegotiation(
        [FromRoute] Guid caseId,
        [FromBody] RenegotiationCreateDto dto,
        CancellationToken cancellationToken)
    {
        if (dto == null) return BadRequest("Payload é obrigatório.");

        var origReceivables = await _context.FinancialReceivables
            .Where(r => r.TenantId == dto.TenantId && dto.OriginalReceivableIds.Contains(r.Id))
            .ToListAsync(cancellationToken);

        if (!origReceivables.Any()) return UnprocessableEntity("Títulos originais não encontrados.");

        decimal origPrincipal = origReceivables.Sum(r => r.Amount);
        decimal origOutstanding = origReceivables.Sum(r => r.Amount - r.PaidAmount);
        decimal negotiatedTotal = Math.Max(0m, origOutstanding - dto.NegotiatedDiscount);
        decimal remainingTotal = Math.Max(0m, negotiatedTotal - dto.DownPaymentAmount);
        decimal installmentAmount = dto.NumberOfInstallments > 0 ? Math.Round(remainingTotal / dto.NumberOfInstallments, 2) : 0m;

        bool requiresApproval = dto.NegotiatedDiscount > 0;

        return Ok(new
        {
            CaseId = caseId,
            OriginalPrincipal = origPrincipal,
            OriginalOutstanding = origOutstanding,
            NegotiatedDiscount = dto.NegotiatedDiscount,
            NegotiatedTotal = negotiatedTotal,
            DownPaymentAmount = dto.DownPaymentAmount,
            NumberOfInstallments = dto.NumberOfInstallments,
            InstallmentAmount = installmentAmount,
            FirstDueDate = dto.FirstDueDate,
            RequiresApproval = requiresApproval,
            IsEphemeralSimulation = true
        });
    }

    /// <summary>
    /// POST /api/v1/collections/cases/{caseId}/renegotiations
    /// Cria uma proposta de renegociação (Status PENDING_APPROVAL ou DRAFT).
    /// </summary>
    [HttpPost("cases/{caseId}/renegotiations")]
    [RequirePermission(Permissions.Finance.ReceivablesRenegotiate)]
    public async Task<IActionResult> CreateRenegotiation(
        [FromRoute] Guid caseId,
        [FromBody] RenegotiationCreateDto dto,
        CancellationToken cancellationToken)
    {
        if (dto == null) return BadRequest("Payload é obrigatório.");
        if (dto.CollectionCaseId != caseId) return BadRequest("CollectionCaseId no payload diverge da rota.");

        var agreement = await _collectionEngine.CreateRenegotiationAgreementAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetRenegotiationById), new { agreementId = agreement.Id, tenantId = dto.TenantId }, agreement);
    }

    /// <summary>
    /// GET /api/v1/collections/renegotiations/{agreementId}
    /// Detalha um acordo de renegociação.
    /// </summary>
    [HttpGet("renegotiations/{agreementId}")]
    [RequirePermission(Permissions.Finance.ReceivablesView)]
    public async Task<IActionResult> GetRenegotiationById(
        [FromRoute] Guid agreementId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var agreement = await _context.DebtRenegotiationAgreements
            .Include(a => a.OriginalReceivables)
            .Include(a => a.Installments)
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == agreementId, cancellationToken);

        if (agreement == null) return NotFound($"Agreement '{agreementId}' não encontrado.");

        return Ok(agreement);
    }

    /// <summary>
    /// POST /api/v1/collections/renegotiations/{agreementId}/submit-for-approval
    /// Submete a renegociação para aprovação da Governança de Alçadas SEM executar a mutação de recebíveis diretamente.
    /// </summary>
    [HttpPost("renegotiations/{agreementId}/submit-for-approval")]
    [RequirePermission(Permissions.Finance.ReceivablesRenegotiate)]
    public async Task<IActionResult> SubmitRenegotiationForApproval(
        [FromRoute] Guid agreementId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;

        var agreement = await _context.DebtRenegotiationAgreements
            .FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == agreementId, cancellationToken);

        if (agreement == null) return NotFound($"Agreement '{agreementId}' não encontrado.");

        var approvalReq = new FinancialApprovalRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SourceEntityType = "DEBT_RENEGOTIATION",
            SourceEntityId = agreementId.ToString(),
            RequestedAmount = 0m,
            Status = FinancialApprovalRequestStatus.PENDING,
            RequestedByUserId = "COLLECTOR",
            Reason = "Exceção em cobrança/renegociação.",
            RequestedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
        };

        _context.Set<FinancialApprovalRequest>().Add(approvalReq);
        agreement.ApprovalRequestId = approvalReq.Id;
        agreement.Status = DebtRenegotiationStatus.PENDING_APPROVAL;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            Message = "Renegociação submetida à Governança com sucesso.",
            ApprovalRequestId = approvalReq.Id,
            AgreementId = agreement.Id,
            Status = agreement.Status
        });
    }
}
