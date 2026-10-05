using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.Modules.Returns.Commands;
using OticaSaas.Domain.Common;
using OticaSaas.Api.Security;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/returns")]
[Authorize]
public class ReturnsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IIdempotencyService _idempotency;

    public ReturnsController(IMediator mediator, IIdempotencyService idempotency)
    {
        _mediator = mediator;
        _idempotency = idempotency;
    }

    private string ComputeSha256Hash(object payload)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    private async Task<ActionResult> ProcessIdempotentRequestAsync(
        string? idempotencyKey, 
        string routeName, 
        object requestPayload, 
        Func<Task<ActionResult>> action, 
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return BadRequest(new { message = "Idempotency-Key is required." });

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        var branchId = Guid.Empty; // Resolve local branch via scope in full app

        var requestHash = ComputeSha256Hash(requestPayload);

        var existing = await _idempotency.TryGetExistingResponseAsync(tenantId, branchId, routeName, idempotencyKey, requestHash, cancellationToken);
        if (existing.Status == "conflict") return StatusCode(409, new { message = "Conflito de idempotência detectado." });
        if (existing.Status == "processing") return StatusCode(409, new { message = "Requisição em processamento." });
        if (existing.IsProcessed && existing.Payload != null)
        {
            return Ok(JsonSerializer.Deserialize<object>(existing.Payload));
        }

        var started = await _idempotency.BeginProcessingAsync(tenantId, branchId, userId, routeName, idempotencyKey, requestHash, cancellationToken);
        if (!started) return StatusCode(409, new { message = "Conflito de idempotência detectado." });

        try
        {
            var result = await action();
            var payloadStr = result is OkObjectResult ok ? JsonSerializer.Serialize(ok.Value) : "";
            
            await _idempotency.SaveResponseAsync(tenantId, branchId, routeName, idempotencyKey, 200, payloadStr, cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            await _idempotency.MarkFailedAsync(tenantId, branchId, routeName, idempotencyKey, ex.Message, cancellationToken);
            throw;
        }
    }

    [HttpPost]
    [Authorize(Policy = "comercial.devolucoes.criar")]
    public Task<ActionResult> Create([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CreateReturnCommand command, CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        command.TenantId = tenantId;
        command.UserId = userId;

        return ProcessIdempotentRequestAsync(idempotencyKey, "CreateReturn", command, async () => 
        {
            var id = await _mediator.Send(command);
            return Ok(id);
        }, ct);
    }

    [HttpPost("{id}/process")]
    [Authorize(Policy = "comercial.devolucoes.processar")]
    public Task<ActionResult> Process([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, Guid id, [FromBody] ProcessReturnCommand command, CancellationToken ct)
    {
        if (id != command.ReturnId) return Task.FromResult<ActionResult>(BadRequest());

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        command.TenantId = tenantId;
        command.UserId = userId;

        return ProcessIdempotentRequestAsync(idempotencyKey, "ProcessReturn", command, async () => 
        {
            await _mediator.Send(command);
            return Ok(new { success = true });
        }, ct);
    }

    [HttpPost("{id}/cancel")]
    [Authorize(Policy = "comercial.devolucoes.cancelar")]
    public Task<ActionResult> Cancel([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, Guid id, [FromBody] CancelReturnCommand command, CancellationToken ct)
    {
        if (id != command.ReturnId) return Task.FromResult<ActionResult>(BadRequest());

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        command.TenantId = tenantId;
        command.UserId = userId;

        return ProcessIdempotentRequestAsync(idempotencyKey, "CancelReturn", command, async () => 
        {
            await _mediator.Send(command);
            return Ok(new { success = true });
        }, ct);
    }
}
