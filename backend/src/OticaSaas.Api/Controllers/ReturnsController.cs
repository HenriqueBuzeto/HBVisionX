using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.Modules.Returns.Commands;
using OticaSaas.Application.Modules.Returns.DTOs;
using OticaSaas.Application.Modules.Returns.Queries;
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

    private Guid ResolveBranchId(Guid fallbackBranchId = default)
    {
        if (Request.Headers.TryGetValue("X-Branch-Id", out var val) && Guid.TryParse(val.FirstOrDefault(), out var branchId) && branchId != Guid.Empty)
        {
            return branchId;
        }
        return fallbackBranchId;
    }

    private async Task<ActionResult> ProcessIdempotentRequestAsync(
        string? idempotencyKey, 
        string routeName, 
        object requestPayload, 
        Guid branchId,
        Func<Task<ActionResult>> action, 
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return BadRequest(new { message = "Idempotency-Key is required." });

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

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

    [HttpGet]
    [RequirePermission(Permissions.Returns.View)]
    public async Task<ActionResult<GetReturnsListResult>> List(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] Guid? branchId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var effectiveBranchId = branchId.HasValue && branchId.Value != Guid.Empty 
            ? branchId.Value 
            : ResolveBranchId();

        var query = new GetReturnsListQuery
        {
            TenantId = tenantId,
            BranchId = effectiveBranchId != Guid.Empty ? effectiveBranchId : null,
            Search = search,
            Status = status,
            Page = page,
            PageSize = pageSize
        };

        var result = await _mediator.Send(query, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Returns.View)]
    public async Task<ActionResult<ReturnDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new GetReturnByIdQuery
        {
            TenantId = tenantId,
            Id = id
        };

        var result = await _mediator.Send(query, ct);
        if (result == null) return NotFound(new { message = "Devolução não encontrada." });

        return Ok(result);
    }

    [HttpGet("sales/lookup")]
    [RequirePermission(Permissions.Returns.Create)]
    public async Task<ActionResult<SaleReturnLookupDto>> LookupSale([FromQuery] string q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q)) return BadRequest(new { message = "Termo de busca obrigatório." });

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new LookupSaleForReturnQuery
        {
            TenantId = tenantId,
            Query = q
        };

        var result = await _mediator.Send(query, ct);
        if (result == null) return NotFound(new { message = "Nenhuma venda elegível encontrada para o termo informado." });

        return Ok(result);
    }

    [HttpPost]
    [RequirePermission(Permissions.Returns.Create)]
    public Task<ActionResult> Create([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CreateReturnCommand command, CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        
        command.TenantId = tenantId;
        command.UserId = userId;
        
        if (command.BranchId == Guid.Empty)
        {
            command.BranchId = ResolveBranchId();
        }

        return ProcessIdempotentRequestAsync(idempotencyKey, "CreateReturn", command, command.BranchId, async () => 
        {
            var id = await _mediator.Send(command, ct);
            return Ok(new { id, message = "Devolução iniciada com sucesso." });
        }, ct);
    }

    [HttpPost("{id:guid}/process")]
    [RequirePermission(Permissions.Returns.Process)]
    public Task<ActionResult> Process([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, Guid id, [FromBody] ProcessReturnCommand command, CancellationToken ct)
    {
        if (id != command.ReturnId) return Task.FromResult<ActionResult>(BadRequest(new { message = "ID incompatível com o corpo da requisição." }));

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        
        command.TenantId = tenantId;
        command.UserId = userId;

        if (command.BranchId == Guid.Empty)
        {
            command.BranchId = ResolveBranchId();
        }

        return ProcessIdempotentRequestAsync(idempotencyKey, "ProcessReturn", command, command.BranchId, async () => 
        {
            await _mediator.Send(command, ct);
            return Ok(new { success = true, message = "Devolução processada com sucesso." });
        }, ct);
    }

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission(Permissions.Returns.Cancel)]
    public Task<ActionResult> Cancel([FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, Guid id, [FromBody] CancelReturnCommand command, CancellationToken ct)
    {
        if (id != command.ReturnId) return Task.FromResult<ActionResult>(BadRequest(new { message = "ID incompatível com o corpo da requisição." }));

        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        
        command.TenantId = tenantId;
        command.UserId = userId;

        if (command.BranchId == Guid.Empty)
        {
            command.BranchId = ResolveBranchId();
        }

        return ProcessIdempotentRequestAsync(idempotencyKey, "CancelReturn", command, command.BranchId, async () => 
        {
            await _mediator.Send(command, ct);
            return Ok(new { success = true, message = "Devolução cancelada com sucesso." });
        }, ct);
    }
}
