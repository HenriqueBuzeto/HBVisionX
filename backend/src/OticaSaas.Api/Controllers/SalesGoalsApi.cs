using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Application.Modules.SalesGoals.Commands;
using OticaSaas.Application.Modules.SalesGoals.DTOs;
using OticaSaas.Application.Modules.SalesGoals.Queries;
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
    private readonly BranchScopeResolver _branchScopeResolver;

    public SalesGoalsApi(IMediator mediator, BranchScopeResolver branchScopeResolver)
    {
        _mediator = mediator;
        _branchScopeResolver = branchScopeResolver;
    }

    [HttpGet]
    [RequirePermission(Permissions.Sales.GoalsView)]
    public async Task<ActionResult<GetSalesGoalsListResult>> GetList(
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

        var query = new GetSalesGoalsListQuery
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
    [RequirePermission(Permissions.Sales.GoalsView)]
    public async Task<ActionResult<SalesGoalDto>> GetById(Guid id, CancellationToken ct)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = new GetSalesGoalByIdQuery { TenantId = tenantId, Id = id };
        var result = await _mediator.Send(query, ct);

        if (result == null) return NotFound(new { message = "Meta comercial não encontrada." });
        return Ok(result);
    }

    [HttpPost]
    [RequirePermission(Permissions.Sales.GoalsManage)]
    public async Task<ActionResult> Create(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] CreateSalesGoalCommand cmd, 
        CancellationToken ct)
    {
        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey ?? Guid.NewGuid().ToString();
        
        var id = await _mediator.Send(cmd, ct);
        return Ok(new { id });
    }

    [HttpPost("progress")]
    [RequirePermission(Permissions.Sales.GoalsManage)]
    public async Task<ActionResult> AdjustProgress(
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, 
        [FromBody] UpdateSalesGoalProgressCommand cmd, 
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return BadRequest(new { message = "Idempotency-Key é obrigatório." });

        cmd.TenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        cmd.IdempotencyKey = idempotencyKey;

        await _mediator.Send(cmd, ct);
        return Ok(new { success = true });
    }
}
