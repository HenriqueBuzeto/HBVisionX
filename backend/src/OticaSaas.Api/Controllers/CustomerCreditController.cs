using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Credit;
using OticaSaas.Application.Services.Credit.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/customers/{customerId}/credit")]
public class CustomerCreditController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly CustomerCreditEngineService _creditEngine;

    public CustomerCreditController(
        AppDbContext context,
        CustomerCreditEngineService creditEngine)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _creditEngine = creditEngine ?? throw new ArgumentNullException(nameof(creditEngine));
    }

    /// <summary>
    /// GET /api/v1/customers/{customerId}/credit/profile
    /// Retorna o perfil de crédito corporativo (Tenant-Wide) do cliente.
    /// </summary>
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) return BadRequest("TenantId é obrigatório.");

        var (currentExp, reservedExp) = await _creditEngine.RebuildExposureAsync(tenantId, customerId, cancellationToken);
        var profile = await _context.CustomerCreditProfiles
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.CustomerId == customerId, cancellationToken);

        if (profile == null) return NotFound($"Perfil de crédito não encontrado para o cliente '{customerId}'.");

        return Ok(new
        {
            profile.TenantId,
            profile.CustomerId,
            profile.ApprovedCreditLimit,
            CurrentExposure = currentExp,
            ReservedExposure = reservedExp,
            AvailableCredit = Math.Max(0m, profile.ApprovedCreditLimit - (currentExp + reservedExp)),
            profile.Score,
            profile.ModelVersion,
            RiskClass = profile.RiskClass.ToString(),
            Status = profile.Status.ToString(),
            profile.LastEvaluatedAt
        });
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/credit/evaluate
    /// Consulta e avalia o crédito para um novo pedido (PDV).
    /// </summary>
    [HttpPost("evaluate")]
    public async Task<IActionResult> EvaluateCredit(
        [FromRoute] Guid customerId,
        [FromBody] CustomerCreditEvaluationRequestDto dto,
        CancellationToken cancellationToken)
    {
        if (dto == null) return BadRequest("Payload é obrigatório.");
        if (dto.CustomerId != customerId) return BadRequest("CustomerId no payload diverge da rota.");

        var result = await _creditEngine.EvaluateCreditForOrderAsync(dto, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/credit/recalculate-score
    /// Recalcula o score comportamental auditável com log explicável append-only.
    /// </summary>
    [HttpPost("recalculate-score")]
    public async Task<IActionResult> RecalculateScore(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) return BadRequest("TenantId é obrigatório.");

        var result = await _creditEngine.CalculateScoreAsync(tenantId, customerId, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// GET /api/v1/customers/{customerId}/credit/score-history
    /// Histórico append-only de recálculos de score.
    /// </summary>
    [HttpGet("score-history")]
    public async Task<IActionResult> GetScoreHistory(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) return BadRequest("TenantId é obrigatório.");

        var history = await _context.CustomerCreditScoreLogs
            .Where(l => l.TenantId == tenantId && l.CustomerId == customerId)
            .OrderByDescending(l => l.EvaluatedAt)
            .ToListAsync(cancellationToken);

        return Ok(history);
    }

    /// <summary>
    /// GET /api/v1/customers/{customerId}/credit/limit-history
    /// Histórico imutável de alterações de limite.
    /// </summary>
    [HttpGet("limit-history")]
    public async Task<IActionResult> GetLimitHistory(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) return BadRequest("TenantId é obrigatório.");

        var history = await _context.CustomerCreditLimitRevisions
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId)
            .OrderByDescending(r => r.EffectiveAt)
            .ToListAsync(cancellationToken);

        return Ok(history);
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/credit/reservations
    /// Cria uma reserva de crédito temporária transacional (Anti-Overbooking PDV).
    /// </summary>
    [HttpPost("reservations")]
    public async Task<IActionResult> CreateReservation(
        [FromRoute] Guid customerId,
        [FromBody] CreditReservationRequestDto dto,
        CancellationToken cancellationToken)
    {
        if (dto == null) return BadRequest("Payload é obrigatório.");
        if (dto.CustomerId != customerId) return BadRequest("CustomerId no payload diverge da rota.");
        if (string.IsNullOrWhiteSpace(dto.IdempotencyKey)) return BadRequest("IdempotencyKey é obrigatória.");

        try
        {
            var result = await _creditEngine.CreateReservationAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetReservations), new { customerId = customerId, tenantId = dto.TenantId }, result);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("IdempotencyKey conflict"))
        {
            return Conflict(new { message = ex.Message });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Insufficient credit"))
        {
            return UnprocessableEntity(new { message = ex.Message });
        }
    }

    /// <summary>
    /// GET /api/v1/customers/{customerId}/credit/reservations
    /// Lista as reservas de crédito do cliente.
    /// </summary>
    [HttpGet("reservations")]
    public async Task<IActionResult> GetReservations(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) return BadRequest("TenantId é obrigatório.");

        var reservations = await _context.CustomerCreditReservations
            .Where(r => r.TenantId == tenantId && r.CustomerId == customerId)
            .OrderByDescending(r => r.ReservedAt)
            .ToListAsync(cancellationToken);

        return Ok(reservations);
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/credit/reservations/{reservationId}/release
    /// Libera uma reserva ativa (cancelamento/abandono do carrinho).
    /// </summary>
    [HttpPost("reservations/{reservationId}/release")]
    public async Task<IActionResult> ReleaseReservation(
        [FromRoute] Guid customerId,
        [FromRoute] Guid reservationId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) return BadRequest("TenantId é obrigatório.");

        await _creditEngine.ReleaseReservationAsync(tenantId, reservationId, cancellationToken);
        return Ok(new { message = "Reserva liberada com sucesso." });
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/credit/reservations/{reservationId}/convert
    /// Converte a reserva em recebível faturado sem gerar dupla exposição.
    /// </summary>
    [HttpPost("reservations/{reservationId}/convert")]
    public async Task<IActionResult> ConvertReservation(
        [FromRoute] Guid customerId,
        [FromRoute] Guid reservationId,
        [FromQuery] Guid tenantId,
        [FromQuery] Guid receivableId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) return BadRequest("TenantId é obrigatório.");
        if (receivableId == Guid.Empty) return BadRequest("ReceivableId é obrigatório.");

        try
        {
            await _creditEngine.ConvertReservationAsync(tenantId, reservationId, receivableId, cancellationToken);
            return Ok(new { message = "Reserva convertida com sucesso." });
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { message = ex.Message });
        }
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/credit/exceptions/submit-for-approval
    /// Submete solicitação de exceção de crédito para a Governança de Alçadas.
    /// </summary>
    [HttpPost("exceptions/submit-for-approval")]
    public async Task<IActionResult> SubmitExceptionForApproval(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        [FromQuery] Guid? branchId,
        [FromQuery] decimal requestedAmount,
        [FromQuery] string saleDraftId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) return BadRequest("TenantId é obrigatório.");

        var approvalRequest = new FinancialApprovalRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            SourceEntityType = "CREDIT_SALE_EXCEPTION",
            SourceEntityId = customerId.ToString(),
            RequestedAmount = requestedAmount,
            Status = FinancialApprovalRequestStatus.PENDING,
            RequestedByUserId = customerId.ToString(),
            Reason = "Exceção de venda a crédito.",
            RequestedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
        };

        _context.Set<FinancialApprovalRequest>().Add(approvalRequest);
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            Message = "Exceção de crédito enviada à Governança de Alçadas com sucesso.",
            ApprovalRequestId = approvalRequest.Id,
            Status = approvalRequest.Status,
            SaleDraftId = saleDraftId
        });
    }

    /// <summary>
    /// POST /api/v1/customers/{customerId}/credit/limit-changes/submit-for-approval
    /// Solicita alteração de limite de crédito via Governança de Alçadas.
    /// </summary>
    [HttpPost("limit-changes/submit-for-approval")]
    public async Task<IActionResult> SubmitLimitChangeForApproval(
        [FromRoute] Guid customerId,
        [FromQuery] Guid tenantId,
        [FromQuery] decimal newLimit,
        [FromQuery] string reason,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty) return BadRequest("TenantId é obrigatório.");

        var approvalRequest = new FinancialApprovalRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SourceEntityType = "CREDIT_LIMIT_CHANGE",
            SourceEntityId = customerId.ToString(),
            RequestedAmount = newLimit,
            Status = FinancialApprovalRequestStatus.PENDING,
            RequestedByUserId = customerId.ToString(),
            Reason = reason ?? "Alteração de limite de crédito.",
            RequestedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
        };

        _context.Set<FinancialApprovalRequest>().Add(approvalRequest);
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            Message = "Solicitação de alteração de limite enviada para a Governança de Alçadas com sucesso.",
            ApprovalRequestId = approvalRequest.Id,
            NewLimit = newLimit,
            Reason = reason
        });
    }
}
