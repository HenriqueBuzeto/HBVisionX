using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.Modules.SalesOrders.Commands;
using OticaSaas.Domain.Common;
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

    public SalesOrdersController(IMediator mediator, IIdempotencyService idempotency)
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
        var branchId = Guid.Empty; // In a real scenario, resolved from BranchScopeResolver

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
    public Task<ActionResult> Create([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CreateSalesOrderCommand command, CancellationToken ct)
    {
        return ProcessIdempotentRequestAsync(idempotencyKey, "CreateSalesOrder", command, async () => 
        {
            var id = await _mediator.Send(command);
            return Ok(id);
        }, ct);
    }

    [HttpPost("{quoteId}/convert")]
    public Task<ActionResult> ConvertFromQuote([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, Guid quoteId, [FromBody] ConvertQuoteToSalesOrderCommand command, CancellationToken ct)
    {
        if (quoteId != command.QuoteId)
            return Task.FromResult<ActionResult>(BadRequest());

        return ProcessIdempotentRequestAsync(idempotencyKey, "ConvertQuoteToSalesOrder", command, async () => 
        {
            var id = await _mediator.Send(command);
            return Ok(id);
        }, ct);
    }

    [HttpPost("{id}/convert-to-sale")]
    public Task<ActionResult> ConvertToSale([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, Guid id, CancellationToken ct)
    {
        var command = new ConvertSalesOrderToSaleCommand { SalesOrderId = id };
        return ProcessIdempotentRequestAsync(idempotencyKey, "ConvertSalesOrderToSale", command, async () => 
        {
            var saleId = await _mediator.Send(command);
            return Ok(saleId);
        }, ct);
    }

    [HttpPost("{id}/confirm")]
    public async Task<ActionResult> Confirm(Guid id)
    {
        await _mediator.Send(new ConfirmSalesOrderCommand { Id = id });
        return NoContent();
    }
}
