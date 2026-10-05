using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
    public async Task<ActionResult<object>> GetAlerts(
        [FromQuery] Guid? branchId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken = default)
    {
        if (!HasPermission(InventoryPermissions.AlertsView)) return Forbid();

        var tenantId = OticaSaas.Api.Security.TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = new GetStockAlertsQuery
        {
            TenantId = tenantId,
            BranchId = branchId
        };

        var result = await sender.Send(query, cancellationToken);
        return Ok(result);
    }
}
