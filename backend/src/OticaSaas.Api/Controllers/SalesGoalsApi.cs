using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.Modules.SalesGoals.Commands;
using OticaSaas.Api.Security;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/sales-goals")]
[Authorize]
public class SalesGoalsApi : ControllerBase
{
    private readonly IMediator _mediator;

    public SalesGoalsApi(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    [Authorize(Policy = "comercial.metas.criar")]
    public async Task<ActionResult> Create([FromBody] CreateSalesGoalCommand cmd, CancellationToken ct)
    {
        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        
        var id = await _mediator.Send(cmd, ct);
        return Ok(new { id });
    }

    // Manual adjustment endpoint (typically this is driven by Domain Events from Sale/Return)
    [HttpPost("progress")]
    [Authorize(Policy = "comercial.metas.ajustar")]
    public async Task<ActionResult> AdjustProgress([FromHeader(Name = "Idempotency-Key")] string idempotencyKey, [FromBody] UpdateSalesGoalProgressCommand cmd, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return BadRequest(new { message = "Idempotency-Key required." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        await _mediator.Send(cmd, ct);
        return Ok(new { success = true });
    }
}
