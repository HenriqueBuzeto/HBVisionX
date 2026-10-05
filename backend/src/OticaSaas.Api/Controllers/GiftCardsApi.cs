using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.Modules.GiftCards.Commands;
using OticaSaas.Api.Security;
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

    [HttpPost("issue")]
    [Authorize(Policy = "comercial.vales.emitir")]
    public async Task<ActionResult> Issue([FromHeader(Name = "Idempotency-Key")] string idempotencyKey, [FromBody] IssueGiftCardCommand cmd, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return BadRequest(new { message = "Idempotency-Key required." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        var id = await _mediator.Send(cmd, ct);
        return Ok(new { id });
    }
}
