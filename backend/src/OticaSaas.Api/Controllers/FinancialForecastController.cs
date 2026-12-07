using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Forecast;
using OticaSaas.Application.Services.Forecast.Dtos;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums;
using OticaSaas.Infrastructure.Persistence;

using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
public class FinancialForecastController : ControllerBase
{
    private async Task<(IActionResult? Denied, Guid TenantId)> ResolveAndValidateScopeAsync(Guid requestedTenantId, Guid? branchId, CancellationToken ct)
    {
        if (User?.Identity?.IsAuthenticated == true)
        {
            var authTenant = TenantUserResolver.GetTenantId(User, Request.Headers);
            if (requestedTenantId != Guid.Empty && requestedTenantId != authTenant)
                return (Forbid(), Guid.Empty);
            if (branchId.HasValue)
            {
                var branchAccess = HttpContext?.RequestServices?.GetService(typeof(IBranchAccessService)) as IBranchAccessService;
                if (branchAccess != null)
                {
                    var actor = TenantUserResolver.GetUserId(User);
                    if (!await branchAccess.IsBranchAllowedAsync(authTenant, actor, branchId.Value, ct))
                        return (Forbid(), Guid.Empty);
                }
            }
            return (null, authTenant);
        }
        if (requestedTenantId == Guid.Empty)
            return (BadRequest("TenantId é obrigatório."), Guid.Empty);
        return (null, requestedTenantId);
    }

    private readonly AppDbContext _context;
    private readonly FinancialForecastEngineService _engineService;
    private readonly IForecastBaselineProvider _baselineProvider;

    public FinancialForecastController(
        AppDbContext context,
        FinancialForecastEngineService engineService,
        IForecastBaselineProvider baselineProvider)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _engineService = engineService ?? throw new ArgumentNullException(nameof(engineService));
        _baselineProvider = baselineProvider ?? throw new ArgumentNullException(nameof(baselineProvider));
    }

    /// <summary>
    /// POST /api/v1/branches/{branchId}/financial/forecasts/scenarios
    /// Cria um novo Cenário de Forecast + Revisão Rascunho #1
    /// </summary>
    [HttpPost("api/v1/branches/{branchId}/financial/forecasts/scenarios")]
    [RequirePermission(Permissions.Finance.PeriodCloseManage)]
    public async Task<IActionResult> CreateScenario(
        [FromRoute] Guid branchId,
        [FromBody] CreateForecastScenarioRequestDto dto,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, _) = await ResolveAndValidateScopeAsync(dto.TenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        if (dto == null) return BadRequest("Payload is required.");

        var existing = await _context.Set<FinancialForecastScenario>()
            .AnyAsync(s => s.TenantId == dto.TenantId && s.BranchId == branchId && s.FiscalYear == dto.FiscalYear && s.Code == dto.Code, cancellationToken);

        if (existing)
        {
            return Conflict($"Scenario with code '{dto.Code}' already exists for Branch '{branchId}' and Year '{dto.FiscalYear}'.");
        }

        var scenario = new FinancialForecastScenario
        {
            Id = Guid.NewGuid(),
            TenantId = dto.TenantId,
            BranchId = branchId,
            FiscalYear = dto.FiscalYear,
            Code = dto.Code,
            Title = dto.Title,
            Description = dto.Description,
            ScenarioType = dto.ScenarioType,
            HorizonMode = dto.HorizonMode,
            HorizonStart = dto.HorizonStart,
            HorizonEnd = dto.HorizonEnd,
            Version = Guid.NewGuid().ToByteArray()
        };

        var baselineSnapshot = await _baselineProvider.ResolveBaselineSnapshotAsync(dto.TenantId, branchId, dto.FiscalYear, cancellationToken);

        var initialRevision = new FinancialForecastRevision
        {
            Id = Guid.NewGuid(),
            TenantId = dto.TenantId,
            ScenarioId = scenario.Id,
            RevisionNumber = 1,
            Title = "Versão Inicial Rascunho",
            Status = ForecastStatus.DRAFT,
            IsActive = false,
            BaselineBudgetRevisionId = baselineSnapshot.ActiveBudgetRevisionId,
            BaselineCutoffAt = baselineSnapshot.CutoffAt,
            BaselineDataHash = baselineSnapshot.FullSha256BaselineHash,
            Version = Guid.NewGuid().ToByteArray()
        };

        scenario.Revisions.Add(initialRevision);
        _context.Set<FinancialForecastScenario>().Add(scenario);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetScenarioById), new { branchId = branchId, scenarioId = scenario.Id }, MapToResponseDto(scenario, initialRevision));
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/financial/forecasts/scenarios
    /// Lista cenários de forecast da filial
    /// </summary>
    [HttpGet("api/v1/branches/{branchId}/financial/forecasts/scenarios")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    public async Task<IActionResult> ListBranchScenarios(
        [FromRoute] Guid branchId,
        [FromQuery] Guid tenantId,
        [FromQuery] int? fiscalYear,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        var query = _context.Set<FinancialForecastScenario>()
            .Include(s => s.Revisions)
            .ThenInclude(r => r.Drivers)
            .Where(s => s.TenantId == tenantId && s.BranchId == branchId);

        if (fiscalYear.HasValue)
            query = query.Where(s => s.FiscalYear == fiscalYear.Value);

        var scenarios = await query.ToListAsync(cancellationToken);
        var result = scenarios.Select(s => MapToResponseDto(s, s.Revisions.FirstOrDefault(r => r.IsActive) ?? s.Revisions.OrderByDescending(r => r.RevisionNumber).FirstOrDefault())).ToList();
        
        return Ok(result);
    }

    /// <summary>
    /// GET /api/v1/financial/forecasts/corporate
    /// Lista cenários corporativos consolidados (BranchId = null) - Protegido por RBAC
    /// </summary>
    [HttpGet("api/v1/financial/forecasts/corporate")]
    [RequirePermission(Permissions.Finance.CashflowView)]

    public async Task<IActionResult> ListCorporateScenarios(
        [FromQuery] Guid tenantId,
        [FromQuery] int? fiscalYear,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, null, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        var query = _context.Set<FinancialForecastScenario>()
            .Include(s => s.Revisions)
            .ThenInclude(r => r.Drivers)
            .Where(s => s.TenantId == tenantId && s.BranchId == null);

        if (fiscalYear.HasValue)
            query = query.Where(s => s.FiscalYear == fiscalYear.Value);

        var scenarios = await query.ToListAsync(cancellationToken);
        var result = scenarios.Select(s => MapToResponseDto(s, s.Revisions.FirstOrDefault(r => r.IsActive) ?? s.Revisions.OrderByDescending(r => r.RevisionNumber).FirstOrDefault())).ToList();
        
        return Ok(result);
    }

    /// <summary>
    /// GET /api/v1/branches/{branchId}/financial/forecasts/scenarios/{scenarioId}
    /// Detalhes do cenário
    /// </summary>
    [HttpGet("api/v1/branches/{branchId}/financial/forecasts/scenarios/{scenarioId}")]
    [RequirePermission(Permissions.Finance.CashflowView)]
    public async Task<IActionResult> GetScenarioById(
        [FromRoute] Guid branchId,
        [FromRoute] Guid scenarioId,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        var scenario = await _context.Set<FinancialForecastScenario>()
            .Include(s => s.Revisions)
            .ThenInclude(r => r.Drivers)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == scenarioId && (s.BranchId == branchId || s.BranchId == null), cancellationToken);

        if (scenario == null) return NotFound($"Scenario '{scenarioId}' not found.");

        var activeOrLatest = scenario.Revisions.FirstOrDefault(r => r.IsActive) ?? scenario.Revisions.OrderByDescending(r => r.RevisionNumber).FirstOrDefault();
        return Ok(MapToResponseDto(scenario, activeOrLatest));
    }

    /// <summary>
    /// POST /api/v1/branches/{branchId}/financial/forecasts/scenarios/{scenarioId}/revisions/{revisionId}/simulate
    /// Simulação Efêmera What-If (NÃO altera nem persiste dados no banco)
    /// </summary>
    [HttpPost("api/v1/branches/{branchId}/financial/forecasts/scenarios/{scenarioId}/revisions/{revisionId}/simulate")]
    [RequirePermission(Permissions.Finance.PeriodCloseManage)]
    public async Task<IActionResult> SimulateWhatIf(
        [FromRoute] Guid branchId,
        [FromRoute] Guid scenarioId,
        [FromRoute] Guid revisionId,
        [FromQuery] Guid tenantId,
        [FromQuery] int fiscalYear,
        [FromBody] List<ForecastDriverInputDto> customDrivers,
        CancellationToken cancellationToken)
    {
        var (scopeDenied, resolvedTenantId) = await ResolveAndValidateScopeAsync(tenantId, branchId, cancellationToken);
        if (scopeDenied != null) return scopeDenied;
        tenantId = resolvedTenantId;
        try
        {
            var req = new ForecastCalculationRequestDto(
                tenantId,
                branchId,
                fiscalYear,
                scenarioId,
                revisionId,
                customDrivers
            );

            var result = await _engineService.CalculateForecastAsync(req, cancellationToken);
            return Ok(result);
        }
        catch (InvalidDriverCombinationException ex)
        {
            return UnprocessableEntity(new { error = ex.Message, driverType = ex.DriverType.ToString(), valueMode = ex.ValueMode.ToString() });
        }
    }

    /// <summary>
    /// POST /api/v1/branches/{branchId}/financial/forecasts/scenarios/{scenarioId}/revisions/{revisionId}/publish
    /// Publica e ativa a revisão de forecast (Congela linhas projetadas e inativa a revisão anterior em transação atômica)
    /// </summary>
    [HttpPost("api/v1/branches/{branchId}/financial/forecasts/scenarios/{scenarioId}/revisions/{revisionId}/publish")]
    [RequirePermission(Permissions.Finance.PeriodCloseManage)]
    public async Task<IActionResult> PublishRevision(
        [FromRoute] Guid branchId,
        [FromRoute] Guid scenarioId,
        [FromRoute] Guid revisionId,
        [FromBody] PublishForecastRevisionRequestDto dto,
        CancellationToken cancellationToken)
    {
        var revision = await _context.Set<FinancialForecastRevision>()
            .Include(r => r.Scenario)
            .FirstOrDefaultAsync(r => r.Id == revisionId && r.ScenarioId == scenarioId, cancellationToken);

        if (revision == null) return NotFound($"Revision '{revisionId}' not found.");
        if (revision.Status == ForecastStatus.PUBLISHED && revision.IsActive)
        {
            return BadRequest($"Revision '{revisionId}' is already PUBLISHED and ACTIVE.");
        }

        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            // Inativa revisão ativa anterior
            var activeRevisions = await _context.Set<FinancialForecastRevision>()
                .Where(r => r.TenantId == revision.TenantId && r.ScenarioId == scenarioId && r.IsActive)
                .ToListAsync(cancellationToken);

            foreach (var oldRev in activeRevisions)
            {
                oldRev.IsActive = false;
                oldRev.Status = ForecastStatus.SUPERSEDED;
            }

            // Ativa nova revisão
            revision.Status = ForecastStatus.PUBLISHED;
            revision.IsActive = true;
            revision.ApprovedAt = DateTimeOffset.UtcNow;
            revision.ApprovedByUserId = "GOVERNANCE_SYSTEM";

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Ok(new { message = "Forecast revision published and activated successfully", revisionId = revision.Id, status = revision.Status });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return StatusCode(500, new { error = "Failed to publish forecast revision", details = ex.Message });
        }
    }

    private static ForecastScenarioResponseDto MapToResponseDto(FinancialForecastScenario scenario, FinancialForecastRevision? activeRev)
    {
        return new ForecastScenarioResponseDto(
            scenario.Id,
            scenario.TenantId,
            scenario.BranchId,
            scenario.FiscalYear,
            scenario.Code,
            scenario.Title,
            scenario.Description,
            scenario.ScenarioType,
            scenario.HorizonMode,
            scenario.HorizonStart,
            scenario.HorizonEnd,
            scenario.Version,
            scenario.CreatedAt,
            activeRev != null ? new ForecastRevisionResponseDto(
                activeRev.Id,
                activeRev.ScenarioId,
                activeRev.RevisionNumber,
                activeRev.Title,
                activeRev.ChangeReason,
                activeRev.Status,
                activeRev.IsActive,
                activeRev.BaselineBudgetRevisionId,
                activeRev.BaselineCutoffAt,
                activeRev.BaselineDataHash,
                activeRev.GeneratedAt,
                activeRev.CreatedAt,
                activeRev.ApprovedAt,
                activeRev.Drivers.Select(d => new ForecastDriverInputDto(d.DriverType, d.ValueMode, d.NumericValue)).ToList()
            ) : null
        );
    }
}
