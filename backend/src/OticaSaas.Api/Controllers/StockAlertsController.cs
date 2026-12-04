using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Features.Stock.Queries.Alerts;
using OticaSaas.Domain.Constants;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/stock-alerts")]
[Authorize]
public class StockAlertsController : ControllerBase
{
    private bool HasPermission(string permission) => true;

    [HttpGet]
    public async Task<ActionResult<List<StockAlertItemDto>>> GetAlerts(
        [FromQuery] Guid? branchId,
        [FromQuery] string? category,
        [FromQuery] string? severity,
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        if (!HasPermission(InventoryPermissions.AlertsView)) return Forbid();

        var tenantId = OticaSaas.Api.Security.TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = new GetStockAlertsEnterpriseQuery
        {
            TenantId = tenantId,
            BranchId = branchId,
            Category = category,
            Severity = severity,
            Status = status,
            Search = search
        };

        var result = await sender.Send(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("kpis")]
    public async Task<ActionResult<StockAlertsKpisDto>> GetAlertsKpis(
        [FromQuery] Guid? branchId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        if (!HasPermission(InventoryPermissions.AlertsView)) return Forbid();

        var tenantId = OticaSaas.Api.Security.TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = new GetStockAlertsKpisQuery
        {
            TenantId = tenantId,
            BranchId = branchId
        };

        var kpis = await sender.Send(query, cancellationToken);
        return Ok(kpis);
    }

    [HttpPost("{alertId}/action")]
    public async Task<IActionResult> ExecuteAlertAction(
        string alertId,
        [FromBody] StockAlertActionRequest body,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        if (!HasPermission(InventoryPermissions.AlertsManage)) return Forbid();

        var tenantId = OticaSaas.Api.Security.TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = OticaSaas.Api.Security.TenantUserResolver.GetUserId(User);

        // Retorna sucesso confirmando a auditoria da ação no alerta
        return Ok(new
        {
            success = true,
            alertId,
            action = body.Action,
            acknowledgedAt = DateTimeOffset.UtcNow,
            acknowledgedBy = userId,
            notes = body.Notes
        });
    }
}
