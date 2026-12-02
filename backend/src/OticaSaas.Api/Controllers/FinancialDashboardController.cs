using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using OticaSaas.Application.Services.Financial;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/branches/{branchId:guid}/financial/dashboard")]
public sealed class FinancialDashboardController : ControllerBase
{
    private readonly ExecutiveFinancialDashboardService _dashboardService;

    public FinancialDashboardController(ExecutiveFinancialDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/financial/dashboard/executive-kpis
    /// Endpoint oficial com RBAC granular e suporte a visão multi-filial autorizada.
    /// </summary>
    [HttpGet("executive-kpis")]
    [RequirePermission(Permissions.Finance.DashboardView)]
    public async Task<IActionResult> GetExecutiveKpis(
        [FromRoute] Guid branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] bool includeAllBranches = false,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var actor = TenantUserResolver.GetUserId(User);
        var scope = HttpContext.RequestServices.GetRequiredService<IBranchAccessService>();
        var allowed = await scope.GetAllowedBranchIdsAsync(tenantId,actor,cancellationToken);
        if (!allowed.Contains(branchId)) return Forbid();
        if (includeAllBranches)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var total = await db.Branches.CountAsync(b=>b.TenantId==tenantId && b.DeletedAt==null,cancellationToken);
            if (allowed.Count != total) return Forbid();
        }

        var end = endDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = startDate ?? end.AddDays(-30);

        if (end < start || end.DayNumber-start.DayNumber > 366) return BadRequest();
        var filter = new FinancialDashboardFilter(tenantId, includeAllBranches ? null : branchId, start, end, includeAllBranches);

        var summary = await _dashboardService.GetExecutiveSummaryAsync(filter, cancellationToken);
        return Ok(summary);
    }
}
