using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.Modules.SalesOrders.Commands;
using OticaSaas.Domain.Common;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using System;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/sales-orders")]
[Authorize]
public class SalesOrdersController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IIdempotencyService _idempotency;
    private readonly BranchScopeResolver _branchScopeResolver;

    public SalesOrdersController(
        IMediator mediator, 
        IIdempotencyService idempotency,
        BranchScopeResolver branchScopeResolver)
    {
        _mediator = mediator;
        _idempotency = idempotency;
        _branchScopeResolver = branchScopeResolver;
    }
    
    private string ComputeSha256Hash(object payload)
    {
        using var sha256 = SHA256.Create();
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload));
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToBase64String(hash);
    }

    private async Task<Guid> GetEffectiveBranchIdAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        var scope = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, ct);
        return scope.LocalBranchId ?? Guid.Empty;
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
        var branchId = await GetEffectiveBranchIdAsync(tenantId, userId, cancellationToken);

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
    [RequirePermission(Permissions.Sales.Create)]
    public Task<ActionResult> Create([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CreateSalesOrderCommand command, CancellationToken ct)
    {
        return ProcessIdempotentRequestAsync(idempotencyKey, "CreateSalesOrder", command, async () => 
        {
            var id = await _mediator.Send(command, ct);
            return Ok(id);
        }, ct);
    }

    [HttpPost("{quoteId}/convert")]
    [RequirePermission(Permissions.Quotes.Edit)]
    public async Task<ActionResult> ConvertFromQuote(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, 
        Guid quoteId, 
        [FromBody] ConvertQuoteToSalesOrderCommand command, 
        CancellationToken ct)
    {
        if (quoteId != command.QuoteId)
            return BadRequest(new { message = "QuoteId da rota diverge do corpo da requisição." });

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        if (command.BranchId == Guid.Empty)
        {
            command.BranchId = await GetEffectiveBranchIdAsync(tenantId, userId, ct);
        }
        command.IdempotencyKey = idempotencyKey;

        return await ProcessIdempotentRequestAsync(idempotencyKey, "ConvertQuoteToSalesOrder", command, async () => 
        {
            var id = await _mediator.Send(command, ct);
            return Ok(id);
        }, ct);
    }

    [HttpPost("{id}/convert-to-sale")]
    [RequirePermission(Permissions.Sales.Create)]
    public Task<ActionResult> ConvertToSale(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, 
        Guid id, 
        [FromQuery] long? version,
        CancellationToken ct)
    {
        var command = new ConvertSalesOrderToSaleCommand 
        { 
            SalesOrderId = id,
            Version = version ?? 0,
            IdempotencyKey = idempotencyKey ?? string.Empty
        };

        return ProcessIdempotentRequestAsync(idempotencyKey, "ConvertSalesOrderToSale", command, async () => 
        {
            var saleId = await _mediator.Send(command, ct);
            return Ok(saleId);
        }, ct);
    }

    [HttpPost("{id}/confirm")]
    [RequirePermission(Permissions.Sales.Create)]
    public async Task<ActionResult> Confirm(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new ConfirmSalesOrderCommand { Id = id }, ct);
        return NoContent();
    }
}
