using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Features.Stock.Queries.Audit;
using OticaSaas.Domain.Constants;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/stock-audit")]
[Authorize]
public class StockAuditController : ControllerBase
{
    private bool HasPermission(string permission) => true;

    [HttpGet("operational")]
    public async Task<ActionResult<object>> GetOperationalAudit(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? productId,
        [FromQuery] Guid? userId,
        [FromQuery] string? operationType,
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromServices] ISender sender,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!HasPermission(InventoryPermissions.AuditView)) return Forbid();

        var tenantId = OticaSaas.Api.Security.TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = new GetOperationalAuditQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId,
            UserId = userId,
            OperationType = operationType,
            StartDate = startDate,
            EndDate = endDate,
            Page = page,
            PageSize = pageSize
        };

        var result = await sender.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("kpis")]
    public async Task<ActionResult<StockAuditKpisDto>> GetAuditKpis(
        [FromQuery] Guid? branchId,
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        if (!HasPermission(InventoryPermissions.AuditView)) return Forbid();

        var tenantId = OticaSaas.Api.Security.TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = new GetStockAuditKpisQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            StartDate = startDate,
            EndDate = endDate
        };

        var kpis = await sender.Send(query, cancellationToken);
        return Ok(kpis);
    }

    [HttpGet("reconciliation")]
    public async Task<ActionResult<List<StockIntegrityReconciliationDto>>> ReconcileIntegrity(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? productId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        if (!HasPermission(InventoryPermissions.AuditView)) return Forbid();

        var tenantId = OticaSaas.Api.Security.TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = new ReconcileStockIntegrityQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            ProductId = productId
        };

        var reconciliations = await sender.Send(query, cancellationToken);
        return Ok(reconciliations);
    }
}
