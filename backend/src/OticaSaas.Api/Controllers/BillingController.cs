using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Billing;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

using OticaSaas.Api.Security;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/billing")]
[Authorize]
public sealed class BillingController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly BillingService _billingService;

    public BillingController(AppDbContext dbContext, BillingService billingService)
    {
        _dbContext = dbContext;
        _billingService = billingService;
    }

    private Guid GetTenantId()
    {
        var tenantClaim = User.FindFirst("tenant_id")?.Value;
        if (string.IsNullOrEmpty(tenantClaim))
            throw new UnauthorizedAccessException();
        return Guid.Parse(tenantClaim);
    }

    [HttpGet("dashboard")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        // Standard SaaS calculation placeholders or db queries
        var mrr = await _dbContext.SubscriptionInvoices
            .Where(i => i.Status == "paid" && i.BillingCycle == "monthly")
            .SumAsync(i => (decimal?)i.Amount, cancellationToken) ?? 0;

        var arr = mrr * 12;

        return Ok(new
        {
            Mrr = mrr,
            Arr = arr,
            OpenInvoicesCount = await _dbContext.SubscriptionInvoices.CountAsync(i => i.Status == "open", cancellationToken)
        });
    }

    [HttpGet("mrr")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    public async Task<IActionResult> GetMrr(CancellationToken cancellationToken)
    {
        var mrr = await _dbContext.SubscriptionInvoices
            .Where(i => i.Status == "paid")
            .SumAsync(i => (decimal?)i.Amount, cancellationToken) ?? 0;

        return Ok(new { Mrr = mrr, NrrPercent = 100.0, Arpa = 150.0 });
    }

    [HttpGet("churn")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    public IActionResult GetChurn()
    {
        return Ok(new
        {
            TenantChurnRate = 1.5, // 1.5%
            MrrChurnRate = 0.8
        });
    }

    [HttpGet("invoices")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    public async Task<IActionResult> GetInvoices(CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var invoices = await _dbContext.SubscriptionInvoices
            .Where(i => i.TenantId == tenantId)
            .OrderByDescending(i => i.DueDate)
            .ToListAsync(cancellationToken);

        return Ok(invoices);
    }

    [HttpGet("commissions")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    public async Task<IActionResult> GetCommissions(CancellationToken cancellationToken)
    {
        var logs = await _dbContext.RepresentativeCommissionLogs
            .Include(l => l.PartnerRepresentative)
            .Include(l => l.SubscriptionInvoice)
            .ToListAsync(cancellationToken);

        return Ok(logs);
    }

    [HttpGet("subscriptions")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    public async Task<IActionResult> GetSubscriptions(CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var sub = await _dbContext.TenantSubscriptions
            .Include(s => s.SubscriptionPlan)
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (sub == null) return NotFound("Assinatura não ativa.");
        return Ok(sub);
    }

    [HttpGet("marketplace")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    public async Task<IActionResult> GetMarketplaceCatalog(CancellationToken cancellationToken)
    {
        var items = await _dbContext.MarketplaceCatalogItems
            .Where(i => i.IsActive)
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("forecast")]
    [RequirePermission(Permissions.Finance.PayablesView)]
    public IActionResult GetForecast()
    {
        return Ok(new
        {
            NextMonthForecast = 125000.00,
            ArrForecast = 1500000.00
        });
    }

    [HttpPost("upgrade")]
    [RequirePermission(Permissions.Admin.CompanyManage)]
    public async Task<IActionResult> UpgradePlan([FromBody] UpgradePlanRequest request, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        try
        {
            await _billingService.ApplyUpgradeAsync(tenantId, request.NewPlanId, DateTimeOffset.UtcNow, cancellationToken);
            return Ok(new { message = "Upgrade processado e fatura pro-rata gerada." });
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }
}

public sealed class UpgradePlanRequest
{
    public Guid NewPlanId { get; set; }
}
