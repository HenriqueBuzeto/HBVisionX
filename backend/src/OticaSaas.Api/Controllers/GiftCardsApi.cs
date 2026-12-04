using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Application.Modules.GiftCards.Commands;
using OticaSaas.Application.Modules.GiftCards.Queries;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/gift-cards")]
[Authorize]
public class GiftCardsApi : ControllerBase
{
    private readonly IMediator _mediator;

    public GiftCardsApi(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("summary")]
    [RequirePermission(Permissions.Sales.View)]
    public async Task<IActionResult> GetSummary(
        [FromQuery] Guid? branchId,
        [FromQuery] string? status,
        [FromQuery] string? search,
        CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new GetGiftCardsSummaryQuery(tenantId, branchId, status, search);
        var result = await _mediator.Send(query, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Sales.View)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new GetGiftCardByIdQuery(tenantId, id);
        var result = await _mediator.Send(query, ct);
        if (result == null) return NotFound(new { message = "Vale-presente não encontrado." });
        return Ok(result);
    }

    [HttpGet("balance")]
    [RequirePermission(Permissions.Sales.View)]
    public async Task<IActionResult> CheckBalance([FromQuery] string code, [FromQuery] Guid branchId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(code)) return BadRequest(new { message = "Código do vale é obrigatório." });
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new CheckGiftCardBalanceQuery(tenantId, code, branchId);
        var result = await _mediator.Send(query, ct);
        if (result == null) return NotFound(new { message = "Vale-presente não encontrado com o código fornecido." });
        return Ok(result);
    }

    [HttpPost("issue")]
    [RequirePermission(Permissions.Sales.Create)]
    public async Task<ActionResult> Issue(
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        [FromBody] IssueGiftCardCommand cmd,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { message = "Idempotency-Key required." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        var id = await _mediator.Send(cmd, ct);
        return Ok(new { id });
    }

    [HttpPost("redeem")]
    [RequirePermission(Permissions.Sales.Create)]
    public async Task<ActionResult> Redeem(
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        [FromBody] RedeemGiftCardCommand cmd,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { message = "Idempotency-Key required." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        await _mediator.Send(cmd, ct);
        return Ok(new { message = "Vale-presente resgatado com sucesso." });
    }

    [HttpPost("reverse")]
    [RequirePermission(Permissions.Sales.Cancel)]
    public async Task<ActionResult> Reverse(
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        [FromBody] ReverseGiftCardCommand cmd,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { message = "Idempotency-Key required." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        await _mediator.Send(cmd, ct);
        return Ok(new { message = "Resgate de vale-presente revertido com sucesso." });
    }

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission(Permissions.Sales.Cancel)]
    public async Task<ActionResult> Cancel(
        Guid id,
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey,
        [FromBody] CancelGiftCardRequest req,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { message = "Idempotency-Key required." });

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var cmd = new CancelGiftCardCommand
        {
            TenantId = tenantId,
            GiftCardId = id,
            ActionType = req?.ActionType ?? "BLOCK",
            SettlementMode = req?.SettlementMode,
            Reason = req?.Reason ?? "Cancelamento manual",
            IdempotencyKey = idempotencyKey
        };

        await _mediator.Send(cmd, ct);
        return Ok(new { message = "Operação de bloqueio/cancelamento realizada com sucesso." });
    }
}

public sealed class CancelGiftCardRequest
{
    public string? ActionType { get; set; } // "BLOCK", "CANCEL"
    public string? SettlementMode { get; set; } // "REFUND_CASH", "TRANSFERRED_NEW_CARD", "FORFEIT_FRAUD"
    public string? Reason { get; set; }
}
