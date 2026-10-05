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
[Route("api/v1/branches/{branchId:guid}/financial/dre")]
public sealed class DreController : ControllerBase
{
    private readonly AccrualDreService _dreService;

    public DreController(AccrualDreService dreService)
    {
        _dreService = dreService;
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/financial/dre/accrual-statement
    /// Endpoint oficial da DRE Gerencial por Competência (Regime Econômico)
    /// </summary>
    [HttpGet("accrual-statement")]
    [RequirePermission(Permissions.Finance.DreView)]
    public async Task<IActionResult> GetAccrualStatement(
        [FromRoute] Guid branchId,
        [FromQuery] int? year,
        [FromQuery] int? month,
        [FromQuery] bool includeAllBranches = false,
        [FromQuery] Guid? costCenterId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        if (includeAllBranches)
        {
            var hasGlobalPermission = User.HasClaim("permission", "financeiro.dre.visualizar_todas_filiais") ||
                                      User.IsInRole("Admin") || User.IsInRole("Owner");
            if (!hasGlobalPermission)
            {
                return Forbid("Acesso negado para consolidação multi-filial da DRE.");
            }
        }

        var now = DateTime.UtcNow;
        var reqYear = year ?? now.Year;
        var reqMonth = month ?? now.Month;

        var filter = new AccrualDreFilter(tenantId, includeAllBranches ? null : branchId, reqYear, reqMonth, includeAllBranches, costCenterId);

        var statement = await _dreService.GetAccrualStatementAsync(filter, cancellationToken);
        return Ok(statement);
    }
}
