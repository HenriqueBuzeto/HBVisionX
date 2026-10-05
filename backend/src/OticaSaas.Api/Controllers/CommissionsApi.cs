using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.Modules.Commissions.Commands;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/commissions")]
[Authorize]
public class CommissionsApi : ControllerBase
{
    private readonly IMediator _mediator;

    public CommissionsApi(IMediator mediator)
    {
        _mediator = mediator;
    }

    // Explicit manual triggering if needed, though usually fired via Domain Events on Sale completion
    [HttpPost("generate/{saleId}")]
    [RequirePermission(Permissions.Commissions.Settle)]
    public async Task<ActionResult> Generate(Guid saleId, CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var cmd = new GenerateCommissionsCommand
        {
            TenantId = tenantId,
            SaleId = saleId
        };

        await _mediator.Send(cmd, ct);
        return Ok(new { success = true });
    }

    [HttpPost("reverse")]
    [RequirePermission(Permissions.Commissions.Settle)]
    public async Task<ActionResult> Reverse([FromHeader(Name = "Idempotency-Key")] string idempotencyKey, [FromBody] ReverseCommissionCommand cmd, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return BadRequest(new { message = "Idempotency-Key required." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        await _mediator.Send(cmd, ct);
        return Ok(new { success = true });
    }
}
