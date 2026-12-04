using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Application.Modules.Commissions.Commands;
using OticaSaas.Application.Modules.Commissions.DTOs;
using OticaSaas.Application.Modules.Commissions.Queries;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/commissions")]
[Authorize]
public sealed class CommissionsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly BranchScopeResolver _branchScopeResolver;

    public CommissionsController(IMediator mediator, BranchScopeResolver branchScopeResolver)
    {
        _mediator = mediator;
        _branchScopeResolver = branchScopeResolver;
    }

    [HttpGet]
    [RequirePermission(Permissions.Commissions.View)]
    public async Task<ActionResult<GetCommissionsListResult>> GetList(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? sellerId,
        [FromQuery] string? competencyPeriod,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // Branch scope validation
        var scope = await _branchScopeResolver.ResolveAsync(tenantId, userId, Request.Headers, ct);

        Guid? targetBranchId = branchId;
        if (scope.Mode == BranchScopeMode.Local && scope.LocalBranchId.HasValue)
        {
            targetBranchId = scope.LocalBranchId.Value;
        }
        else if (scope.Mode == BranchScopeMode.Group && targetBranchId.HasValue && !scope.AllowedBranchIds.Contains(targetBranchId.Value))
        {
            return Forbid();
        }

        var query = new GetCommissionsListQuery
        {
            TenantId = tenantId,
            BranchId = targetBranchId,
            SellerId = sellerId,
            CompetencyPeriod = competencyPeriod,
            Status = status,
            Search = search,
            Page = page,
            PageSize = pageSize
        };

        var result = await _mediator.Send(query, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Commissions.View)]
    public async Task<ActionResult<CommissionEntryDto>> GetById(Guid id, CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new GetCommissionByIdQuery { TenantId = tenantId, Id = id };
        var result = await _mediator.Send(query, ct);

        if (result == null) return NotFound(new { message = "Comissão não encontrada." });
        return Ok(result);
    }

    [HttpPost("generate/{saleId:guid}")]
    [RequirePermission(Permissions.Commissions.Settle)]
    public async Task<ActionResult> Generate(Guid saleId, CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var cmd = new GenerateCommissionsCommand { TenantId = tenantId, SaleId = saleId };
        await _mediator.Send(cmd, ct);
        return Ok(new { success = true });
    }

    [HttpPost("reverse")]
    [RequirePermission(Permissions.Commissions.Settle)]
    public async Task<ActionResult> Reverse(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] ReverseCommissionCommand cmd,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { message = "Idempotency-Key é obrigatório." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        await _mediator.Send(cmd, ct);
        return Ok(new { success = true });
    }

    [HttpPost("approve")]
    [RequirePermission(Permissions.Commissions.Settle)]
    public async Task<ActionResult> Approve(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] ApproveCommissionsCommand cmd,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { message = "Idempotency-Key é obrigatório." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        var count = await _mediator.Send(cmd, ct);
        return Ok(new { success = true, approvedCount = count });
    }

    [HttpPost("settle")]
    [RequirePermission(Permissions.Commissions.Settle)]
    public async Task<ActionResult> Settle(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] SettleCommissionBatchCommand cmd,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return BadRequest(new { message = "Idempotency-Key é obrigatório." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        var settlementId = await _mediator.Send(cmd, ct);
        return Ok(new { success = true, settlementId });
    }
}
