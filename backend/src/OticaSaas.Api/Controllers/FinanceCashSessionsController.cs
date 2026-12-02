using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("finance/cash-sessions")]
public sealed class FinanceCashSessionsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FinanceCashSessionsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private Task<IReadOnlyList<Guid>> AllowedBranchesAsync(Guid tenantId, CancellationToken ct) =>
        new BranchAccessService(_dbContext).GetAllowedBranchIdsAsync(tenantId, TenantUserResolver.GetUserId(User), ct);

    [HttpGet]
    [RequirePermission(Permissions.Cash.SessionView)]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? status,
        [FromQuery] Guid? branchId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);

        if (branchId.HasValue && !allowedBranches.Contains(branchId.Value)) return Forbid();
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.CashSessions
            .AsNoTracking()
            .Include(cs => cs.Branch)
            .Where(cs => cs.TenantId == tenantId && allowedBranches.Contains(cs.BranchId));

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(cs => cs.Status == status);
        }

        if (branchId.HasValue)
        {
            query = query.Where(cs => cs.BranchId == branchId.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(cs => cs.OpenedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total
        });
    }

    [HttpGet("current")]
    [RequirePermission(Permissions.Cash.SessionView)]
    public async Task<ActionResult<CashSession>> GetCurrent(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);

        var cashSession = await _dbContext.CashSessions
            .AsNoTracking()
            .Include(cs => cs.Branch)
            .Include(cs => cs.Movements)
            .Where(cs => cs.TenantId == tenantId && allowedBranches.Contains(cs.BranchId) && cs.Status == "open")
            .OrderByDescending(cs => cs.OpenedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (cashSession == null)
        {
            return NotFound(new { message = "Nenhuma sessão de caixa aberta encontrada." });
        }

        return Ok(cashSession);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Cash.SessionView)]
    public async Task<ActionResult<CashSession>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);

        var cashSession = await _dbContext.CashSessions
            .AsNoTracking()
            .Include(cs => cs.Branch)
            .Include(cs => cs.Movements)
            .FirstOrDefaultAsync(cs => cs.Id == id && cs.TenantId == tenantId && allowedBranches.Contains(cs.BranchId), cancellationToken);

        if (cashSession == null)
        {
            return NotFound(new { message = "Sessão de caixa não encontrada." });
        }

        return Ok(cashSession);
    }

    [HttpPost]
    [RequirePermission(Permissions.Cash.SessionOpen)]
    public async Task<ActionResult<CashSession>> Open([FromBody] OpenCashSessionRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);

        if (!allowedBranches.Contains(request.BranchId)) return Forbid();
        var actor = TenantUserResolver.GetUserId(User);
        if (request.OpeningAmount < 0 || string.IsNullOrWhiteSpace(request.CashId)) return BadRequest(new { message = "Dados de abertura inválidos." });
        if (request.OperatorUserId is not null && (!Guid.TryParse(request.OperatorUserId, out var operatorId) || operatorId != actor)) return Forbid();

        var cashSession = new CashSession
        {
            TenantId = tenantId,
            BranchId = request.BranchId,
            CashId = request.CashId,
            CashLabel = request.CashLabel,
            OperatorUserId = request.OperatorUserId,
            OperatorName = request.OperatorName,
            Shift = request.Shift,
            InitialByMethodCents = request.InitialByMethodCents,
            OpenedBy = actor,
            OpenedAt = DateTimeOffset.UtcNow,
            Status = "open",
            OpeningAmount = request.OpeningAmount
        };

        _dbContext.CashSessions.Add(cashSession);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = cashSession.Id }, cashSession);
    }

    [HttpPut("{id:guid}/close")]
    [RequirePermission(Permissions.Cash.SessionClose)]
    public async Task<ActionResult<CashSession>> Close(Guid id, [FromBody] CloseCashSessionRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);

        var cashSession = await _dbContext.CashSessions
            .FirstOrDefaultAsync(cs => cs.Id == id && cs.TenantId == tenantId && allowedBranches.Contains(cs.BranchId), cancellationToken);

        if (cashSession == null)
        {
            return NotFound(new { message = "Sessão de caixa não encontrada." });
        }

        if (cashSession.Status != "open")
        {
            return BadRequest(new { message = "Apenas sessões abertas podem ser fechadas." });
        }

        var actor = TenantUserResolver.GetUserId(User);
        if (cashSession.OpenedBy != actor)
        {
            var engine = HttpContext.RequestServices.GetRequiredService<IPermissionEngine>();
            var decision = await engine.EvaluateAsync(tenantId, actor, Permissions.Cash.SessionCloseOthers, EnforcementMode.Enforced, cancellationToken);
            if (!decision.Allowed) return Forbid();
        }
        if (request.ClosingAmount < 0) return BadRequest(new { message = "Saldo de fechamento inválido." });
        cashSession.ClosedBy = actor;
        cashSession.ClosedAt = DateTimeOffset.UtcNow;
        cashSession.Status = "closed";
        cashSession.ClosingAmount = request.ClosingAmount;
        cashSession.Notes = request.Notes;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(cashSession);
    }
}

public record OpenCashSessionRequest(
    Guid BranchId,
    string CashId,
    string? CashLabel,
    string? OperatorUserId,
    string? OperatorName,
    string? Shift,
    Dictionary<string, long>? InitialByMethodCents,
    Guid OpenedBy,
    decimal OpeningAmount
);

public record CloseCashSessionRequest(Guid ClosedBy, decimal ClosingAmount, string? Notes);
