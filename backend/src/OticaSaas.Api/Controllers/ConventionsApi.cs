using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.Modules.Conventions.Commands;
using OticaSaas.Api.Security;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/conventions")]
[Authorize]
public class ConventionsApi : ControllerBase
{
    private readonly IMediator _mediator;

    public ConventionsApi(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("apply-to-sale")]
    [Authorize(Policy = "comercial.convenios.aplicar")]
    public async Task<ActionResult> ApplyToSale([FromHeader(Name = "Idempotency-Key")] string idempotencyKey, [FromBody] ApplyConventionToSaleCommand cmd, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return BadRequest(new { message = "Idempotency-Key required." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        var id = await _mediator.Send(cmd, ct);
        return Ok(new { id });
    }
}
