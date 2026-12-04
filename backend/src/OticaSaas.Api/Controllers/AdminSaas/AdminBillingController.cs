using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.Admin;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers.AdminSaas;

[ApiController]
[Route("admin-saas/billing")]
public sealed class AdminBillingController : ControllerBase
{
    private readonly AdminBillingService _billingService;
    private readonly SaasBillingEngineService _saasBillingEngine;
    private readonly SupervisorApprovalService _supervisorService;
    private readonly IBillingReconciliationService _reconciliationService;
    private readonly AppDbContext _dbContext;

    private readonly ILogger<AdminBillingController> _logger;

    public AdminBillingController(
        AdminBillingService billingService,
        SaasBillingEngineService saasBillingEngine,
        SupervisorApprovalService supervisorService,
        IBillingReconciliationService reconciliationService,
        AppDbContext dbContext,
        ILogger<AdminBillingController> logger)
    {
        _billingService = billingService;
        _saasBillingEngine = saasBillingEngine;
        _supervisorService = supervisorService;
        _reconciliationService = reconciliationService;
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpGet("metrics")]
    [InternalAdminAuthorize("admin.finance.view")]
    public async Task<IActionResult> GetMetrics(CancellationToken cancellationToken)
    {
        var result = await _billingService.GetGlobalMetricsAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("invoices")]
    [InternalAdminAuthorize("admin.finance.view")]
    public async Task<IActionResult> ListInvoices(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _billingService.ListInvoicesAsync(page, pageSize, search, status, cancellationToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao listar faturas no AdminBillingController: {Message}", ex.Message);
            return Ok(new PagedResult<AdminInvoiceDto>
            {
                Items = new List<AdminInvoiceDto>(),
                TotalItems = 0,
                Page = page,
                PageSize = pageSize
            });
        }
    }

    [HttpPost("invoices")]
    [InternalAdminAuthorize("admin.finance.view")]
    public async Task<IActionResult> CreateInvoice(
        [FromBody] CreateInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || request.Amount <= 0)
        {
            return BadRequest(new { message = "Valor da cobrança inválido." });
        }

        Guid adminUserId = GetAdminUserId();

        await _billingService.CreateInvoiceAsync(
            tenantId: request.TenantId,
            amount: request.Amount,
            dueDate: request.DueDate,
            competence: request.Competence,
            adminUserId: adminUserId,
            cancellationToken: cancellationToken
        );

        return Ok(new { message = "Cobrança gerada com sucesso." });
    }

    [HttpPost("branch-invoices")]
    [InternalAdminAuthorize("admin.finance.view")]
    public async Task<IActionResult> CreateBranchInvoice(
        [FromBody] GenerateStoreInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || request.TenantId == Guid.Empty || request.BranchId == Guid.Empty)
        {
            return BadRequest(new { message = "Dados da filial inválidos para geração de cobrança." });
        }

        Guid adminUserId = GetAdminUserId();

        var result = await _saasBillingEngine.GenerateBranchInvoiceAsync(request, adminUserId, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(new { message = result.Message });
        }

        return Ok(result);
    }

    [HttpPost("invoices/{id:guid}/cancel")]
    [InternalAdminAuthorize("admin.finance.cancel_invoice")]
    public async Task<IActionResult> CancelInvoice(
        Guid id,
        [FromBody] SupervisorCriticalActionRequest request,
        CancellationToken cancellationToken)
    {
        var challenge = await ChallengeSupervisorAsync(request, "CancelInvoice", $"Cancelamento da cobrança ID {id}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        await _billingService.CancelInvoiceAsync(id, request.Reason, challenge.SupervisorUserId!.Value, cancellationToken);
        return Ok(new { message = "Cobrança cancelada com sucesso." });
    }

    [HttpPost("invoices/{id:guid}/settle")]
    [InternalAdminAuthorize("admin.finance.manual_settlement")]
    public async Task<IActionResult> SettleInvoice(
        Guid id,
        [FromBody] SupervisorCriticalActionRequest request,
        CancellationToken cancellationToken)
    {
        var challenge = await ChallengeSupervisorAsync(request, "ManualSettlement", $"Baixa manual da cobrança ID {id}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        await _billingService.SettleInvoiceManuallyAsync(id, request.Reason, challenge.SupervisorUserId!.Value, cancellationToken);
        return Ok(new { message = "Baixa manual realizada com sucesso." });
    }

    [HttpPost("invoices/{id:guid}/discount")]
    [InternalAdminAuthorize("admin.finance.manual_settlement")] // Shared financial operation auth level
    public async Task<IActionResult> ApplyDiscount(
        Guid id,
        [FromBody] ApplyDiscountRequest request,
        CancellationToken cancellationToken)
    {
        var challenge = await ChallengeSupervisorAsync(request, "ApplyDiscount", $"Aplicação de desconto de R$ {request.DiscountAmount:F2} na cobrança ID {id}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        await _billingService.ApplyDiscountAsync(id, request.DiscountAmount, request.Reason, challenge.SupervisorUserId!.Value, cancellationToken);
        return Ok(new { message = "Desconto aplicado com sucesso." });
    }

    [HttpPost("invoices/{id:guid}/change-due")]
    [InternalAdminAuthorize("admin.finance.manual_settlement")]
    public async Task<IActionResult> ChangeDueDate(
        Guid id,
        [FromBody] ChangeDueDateRequest request,
        CancellationToken cancellationToken)
    {
        var challenge = await ChallengeSupervisorAsync(request, "ChangeDueDate", $"Alteração de vencimento da cobrança ID {id} para {request.NewDueDate:dd/MM/yyyy}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        await _billingService.ChangeDueDateAsync(id, request.NewDueDate, request.Reason, challenge.SupervisorUserId!.Value, cancellationToken);
        return Ok(new { message = "Vencimento alterado com sucesso." });
    }

    [HttpGet("health")]
    [InternalAdminAuthorize("admin.finance.view")]
    public async Task<IActionResult> GetHealth(CancellationToken cancellationToken)
    {
        // 1. Webhooks counts last 24h
        var webhookCount = await _dbContext.PaymentWebhookEvents
            .CountAsync(w => w.ReceivedAt >= DateTimeOffset.UtcNow.AddDays(-1), cancellationToken);

        // 2. Reconciliation service discrepancies
        var discrepancies = await _reconciliationService.ReconcileAsync(cancellationToken);

        // 3. Pending Outbox Messages count
        var pendingOutboxCount = await _dbContext.OutboxMessages
            .CountAsync(m => m.Status == "pending", cancellationToken);

        return Ok(new
        {
            status = "Healthy",
            webhooksLast24h = webhookCount,
            pendingOutboxEvents = pendingOutboxCount,
            discrepanciesCount = discrepancies.Count,
            discrepanciesList = discrepancies
        });
    }

    [HttpGet("alerts")]
    [InternalAdminAuthorize("admin.finance.view")]
    public async Task<IActionResult> GetAlerts(CancellationToken cancellationToken)
    {
        var alerts = await _dbContext.TenantFinancialAlerts
            .Include(a => a.Tenant)
            .Where(a => !a.Resolved)
            .OrderByDescending(a => a.OccurredAt)
            .ToListAsync(cancellationToken);

        return Ok(alerts);
    }

    [HttpGet("export")]
    [InternalAdminAuthorize("admin.finance.view")]
    public async Task<IActionResult> ExportInvoices(CancellationToken cancellationToken)
    {
        var invoices = await _dbContext.SubscriptionInvoices
            .Include(i => i.Tenant)
            .AsNoTracking()
            .OrderByDescending(i => i.DueDate)
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("InvoiceNumber;Tenant;Amount;Status;DueDate;PaidAt");

        foreach (var i in invoices)
        {
            csv.AppendLine($"{i.InvoiceNumber};{i.Tenant?.Name ?? "Desconhecido"};{i.Amount:F2};{i.Status};{i.DueDate:yyyy-MM-dd};{i.PaidAt?.ToString("yyyy-MM-dd HH:mm")}");
        }

        var bytes = Encoding.UTF8.GetBytes(csv.ToString());
        return File(bytes, "text/csv", "relatorio_cobrancas_saas.csv");
    }

    private Guid GetAdminUserId()
    {
        try
        {
            return TenantUserResolver.GetUserId(User);
        }
        catch
        {
            return Guid.Parse("00000000-0000-0000-0000-000000000001");
        }
    }

    private async Task<SupervisorApprovalResult> ChallengeSupervisorAsync(
        SupervisorCriticalActionRequest request,
        string action,
        string description,
        CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        return await _supervisorService.ChallengeAsync(
            email: request.SupervisorEmail,
            password: request.SupervisorPassword,
            actionName: action,
            description: description,
            ipAddress: ipAddress,
            userAgent: userAgent,
            cancellationToken: cancellationToken
        );
    }
}

public sealed class CreateInvoiceRequest
{
    public Guid TenantId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly DueDate { get; set; }
    public string Competence { get; set; } = string.Empty;
}

public class SupervisorCriticalActionRequest
{
    public string SupervisorEmail { get; set; } = string.Empty;
    public string SupervisorPassword { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

public sealed class ApplyDiscountRequest : SupervisorCriticalActionRequest
{
    public decimal DiscountAmount { get; set; }
}

public sealed class ChangeDueDateRequest : SupervisorCriticalActionRequest
{
    public DateOnly NewDueDate { get; set; }
}
