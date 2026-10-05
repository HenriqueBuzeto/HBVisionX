using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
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
    [HasPermission("financial", "view")]
    public async Task<IActionResult> GetExecutiveKpis(
        [FromRoute] Guid branchId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] bool includeAllBranches = false,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        // Se solicitar todas as filiais, validar se o usuário tem a permissão de escopo global
        if (includeAllBranches)
        {
            var hasGlobalPermission = User.HasClaim("permission", "financeiro.dashboard.visualizar_todas_filiais") ||
                                      User.IsInRole("Admin") || User.IsInRole("Owner");
            if (!hasGlobalPermission)
            {
                return Forbid("Acesso negado para consolidação multi-filial.");
            }
        }

        var end = endDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var start = startDate ?? end.AddDays(-30);

        var filter = new FinancialDashboardFilter(tenantId, includeAllBranches ? null : branchId, start, end, includeAllBranches);

        var summary = await _dashboardService.GetExecutiveSummaryAsync(filter, cancellationToken);
        return Ok(summary);
    }
}
