using System.Text.Json;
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
    private readonly IPermissionEngine _permissionEngine;

    public FinanceCashSessionsController(AppDbContext dbContext, IPermissionEngine permissionEngine)
    {
        _dbContext = dbContext;
        _permissionEngine = permissionEngine;
    }

    private async Task<bool> HasPermissionAsync(Guid tenantId, Guid userId, string permissionKey, CancellationToken cancellationToken)
    {
        var decision = await _permissionEngine.EvaluateAsync(tenantId, userId, permissionKey, EnforcementMode.Enforced, cancellationToken);
        return decision.Allowed;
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
        var userId = TenantUserResolver.GetUserId(User);
        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);
        var canViewBalance = await HasPermissionAsync(tenantId, userId, Permissions.Cash.BalanceView, cancellationToken);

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

        var sessions = await query
            .OrderByDescending(cs => cs.OpenedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = sessions.Select(cs => SanitizeSession(cs, canViewBalance)).ToList();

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
    public async Task<ActionResult<object>> GetCurrent(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);
        var canViewBalance = await HasPermissionAsync(tenantId, userId, Permissions.Cash.BalanceView, cancellationToken);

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

        return Ok(SanitizeSession(cashSession, canViewBalance));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Cash.SessionView)]
    public async Task<ActionResult<object>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);
        var canViewBalance = await HasPermissionAsync(tenantId, userId, Permissions.Cash.BalanceView, cancellationToken);

        var cashSession = await _dbContext.CashSessions
            .AsNoTracking()
            .Include(cs => cs.Branch)
            .Include(cs => cs.Movements)
            .FirstOrDefaultAsync(cs => cs.Id == id && cs.TenantId == tenantId && allowedBranches.Contains(cs.BranchId), cancellationToken);

        if (cashSession == null)
        {
            return NotFound(new { message = "Sessão de caixa não encontrada." });
        }

        return Ok(SanitizeSession(cashSession, canViewBalance));
    }

    [HttpGet("{id:guid}/movements")]
    [RequirePermission(Permissions.Cash.SessionView)]
    public async Task<ActionResult<object>> GetMovements(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        var canViewBalance = await HasPermissionAsync(tenantId, userId, Permissions.Cash.BalanceView, cancellationToken);

        var cashSession = await _dbContext.CashSessions
            .AsNoTracking()
            .Include(cs => cs.Movements)
            .FirstOrDefaultAsync(cs => cs.Id == id && cs.TenantId == tenantId, cancellationToken);

        if (cashSession == null)
        {
            return NotFound(new { message = "Sessão de caixa não encontrada." });
        }

        var movements = cashSession.Movements.OrderByDescending(m => m.CreatedAt).ToList();

        if (!canViewBalance)
        {
            // Retorna apenas a lista de movimentos sem os totalizadores de saldo esperado do caixa
            return Ok(new
            {
                items = movements.Select(m => new
                {
                    m.Id,
                    m.TenantId,
                    m.BranchId,
                    m.CashSessionId,
                    m.Type,
                    m.Category,
                    m.Amount,
                    m.TerminalId,
                    m.CorrelationId,
                    m.PaymentMethod,
                    m.Description,
                    m.CreatedAt,
                    m.CreatedBy
                }).ToList(),
                totals = (object?)null
            });
        }

        var grossIn = movements.Where(m => m.Type == "in" || m.Type == "supply").Sum(m => m.Amount);
        var grossOut = movements.Where(m => m.Type == "out" || m.Type == "withdrawal").Sum(m => m.Amount);
        var net = grossIn - grossOut;

        var byMethod = movements
            .GroupBy(m => string.IsNullOrWhiteSpace(m.PaymentMethod) ? "dinheiro" : m.PaymentMethod.ToLowerInvariant())
            .ToDictionary(
                g => g.Key,
                g => (long)(g.Sum(m => (m.Type == "in" || m.Type == "supply" ? 1 : -1) * m.Amount) * 100)
            );

        return Ok(new
        {
            items = movements.Select(m => new
            {
                m.Id,
                m.TenantId,
                m.BranchId,
                m.CashSessionId,
                m.Type,
                m.Category,
                m.Amount,
                m.TerminalId,
                m.CorrelationId,
                m.PaymentMethod,
                m.Description,
                m.CreatedAt,
                m.CreatedBy
            }).ToList(),
            totals = new
            {
                grossInCents = (long)(grossIn * 100),
                grossOutCents = (long)(grossOut * 100),
                netCents = (long)(net * 100),
                byMethodCents = byMethod
            }
        });
    }

    [HttpPost]
    [RequirePermission(Permissions.Cash.SessionOpen)]
    public async Task<ActionResult<CashSession>> Open([FromBody] OpenCashSessionRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);
        if (!allowedBranches.Contains(request.BranchId)) return Forbid();
        var userId = TenantUserResolver.GetUserId(User);
        if (request.OpeningAmount < 0 || string.IsNullOrWhiteSpace(request.CashId)) return BadRequest(new { message = "Dados de abertura inválidos." });
        if (request.OperatorUserId is not null && (!Guid.TryParse(request.OperatorUserId, out var operatorId) || operatorId != userId)) return Forbid();

        var cashSession = new CashSession
        {
            TenantId = tenantId,
            BranchId = request.BranchId,
            CashId = request.CashId,
            CashLabel = request.CashLabel,
            OperatorUserId = request.OperatorUserId ?? userId.ToString(),
            OperatorName = request.OperatorName,
            Shift = request.Shift,
            InitialByMethodCents = request.InitialByMethodCents,
            OpenedBy = userId,
            OpenedAt = DateTimeOffset.UtcNow,
            Status = "open",
            OpeningAmount = request.OpeningAmount
        };

        _dbContext.CashSessions.Add(cashSession);

        // Registro de Auditoria Oficial
        var audit = new AuditEvent
        {
            TenantId = tenantId,
            BranchId = request.BranchId,
            ActorUserId = userId,
            OccurredAt = DateTimeOffset.UtcNow,
            Action = "CASH_SESSION_OPEN",
            EntityType = nameof(CashSession),
            EntityId = cashSession.Id,
            Metadata = JsonSerializer.Serialize(new { cashSession.CashId, cashSession.OpeningAmount, cashSession.Shift })
        };
        _dbContext.AuditEvents.Add(audit);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = cashSession.Id }, cashSession);
    }

    // Suporta tanto PUT quanto POST para fechar a sessão
    [HttpPut("{id:guid}/close")]
    [HttpPost("{id:guid}/close")]
    [RequirePermission(Permissions.Cash.SessionClose)]
    public async Task<ActionResult<object>> Close(Guid id, [FromBody] CloseCashSessionRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);
        var allowedBranches = await AllowedBranchesAsync(tenantId, cancellationToken);
        var canViewBalance = await HasPermissionAsync(tenantId, userId, Permissions.Cash.BalanceView, cancellationToken);

        // Bloqueio atômico com transação para evitar fechamentos concorrentes
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var cashSession = await _dbContext.CashSessions
            .Include(cs => cs.Movements)
            .FirstOrDefaultAsync(cs => cs.Id == id && cs.TenantId == tenantId && allowedBranches.Contains(cs.BranchId), cancellationToken);

        if (cashSession == null)
        {
            return NotFound(new { message = "Sessão de caixa não encontrada." });
        }

        if (cashSession.Status != "open")
        {
            return BadRequest(new { message = "Apenas sessões abertas podem ser fechadas." });
        }

        if (cashSession.OpenedBy != userId)
        {
            var canCloseOthers = await HasPermissionAsync(tenantId, userId, Permissions.Cash.SessionCloseOthers, cancellationToken);
            if (!canCloseOthers) return Forbid();
        }

        // 1. Obter valor contado enviado (em reais)
        var countedAmount = request.CountedAmount ?? request.ClosingAmount;
        if (countedAmount < 0)
        {
            return BadRequest(new { message = "O valor contado não pode ser negativo." });
        }

        // 2. Apuração autoritativa de saldo esperado no servidor (Server-side calculation)
        var grossIn = cashSession.Movements
            .Where(m => (m.Type == "in" || m.Type == "supply") && (string.IsNullOrWhiteSpace(m.PaymentMethod) || m.PaymentMethod == "cash" || m.PaymentMethod == "dinheiro"))
            .Sum(m => m.Amount);

        var grossOut = cashSession.Movements
            .Where(m => (m.Type == "out" || m.Type == "withdrawal") && (string.IsNullOrWhiteSpace(m.PaymentMethod) || m.PaymentMethod == "cash" || m.PaymentMethod == "dinheiro"))
            .Sum(m => m.Amount);

        var expectedCashAmount = cashSession.OpeningAmount + grossIn - grossOut;
        var differenceAmount = countedAmount - expectedCashAmount;

        // 3. Atualizar estado da sessão
        cashSession.ClosedBy = userId;
        cashSession.ClosedAt = DateTimeOffset.UtcNow;
        cashSession.Status = "closed";
        cashSession.ClosingAmount = countedAmount;
        cashSession.Notes = request.Notes ?? request.Justification;

        // 4. Registrar auditoria detalhada com a apuração de valores
        var audit = new AuditEvent
        {
            TenantId = tenantId,
            BranchId = cashSession.BranchId,
            ActorUserId = userId,
            OccurredAt = DateTimeOffset.UtcNow,
            Action = "CASH_SESSION_CLOSE",
            EntityType = nameof(CashSession),
            EntityId = cashSession.Id,
            Before = JsonSerializer.Serialize(new { status = "open", cashSession.OpeningAmount }),
            After = JsonSerializer.Serialize(new
            {
                status = "closed",
                countedAmount,
                expectedCashAmount,
                differenceAmount,
                notes = cashSession.Notes
            }),
            Metadata = JsonSerializer.Serialize(new
            {
                blindClose = !canViewBalance,
                countedAmount,
                expectedCashAmount,
                differenceAmount
            })
        };
        _dbContext.AuditEvents.Add(audit);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        // 5. Retornar resposta sanitizada com base na alçada do usuário
        if (!canViewBalance)
        {
            return Ok(new
            {
                message = "Caixa fechado com sucesso.",
                sessionId = cashSession.Id,
                status = cashSession.Status,
                closedAt = cashSession.ClosedAt,
                countedAmount = countedAmount
            });
        }

        return Ok(new
        {
            message = "Caixa fechado com sucesso.",
            session = SanitizeSession(cashSession, canViewBalance),
            countedAmount = countedAmount,
            expectedAmount = expectedCashAmount,
            differenceAmount = differenceAmount
        });
    }

    private static object SanitizeSession(CashSession session, bool canViewBalance)
    {
        return new
        {
            session.Id,
            session.TenantId,
            session.BranchId,
            session.CashId,
            session.CashLabel,
            session.OperatorUserId,
            session.OperatorName,
            session.Shift,
            session.OpenedBy,
            session.OpenedAt,
            session.ClosedBy,
            session.ClosedAt,
            session.Status,
            session.Notes,
            OpeningAmount = canViewBalance ? (decimal?)session.OpeningAmount : null,
            ClosingAmount = canViewBalance ? (decimal?)session.ClosingAmount : null,
            InitialByMethodCents = canViewBalance ? session.InitialByMethodCents : null
        };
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

public record CloseCashSessionRequest(
    Guid? ClosedBy,
    decimal ClosingAmount,
    decimal? CountedAmount,
    string? Notes,
    string? Justification,
    Dictionary<string, long>? CountedByMethodCents
);
