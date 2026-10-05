using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/tenants")]
[AllowAnonymous]
public sealed class TenantsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public TenantsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("block-info")]
    public async Task<IActionResult> GetBlockInfo(CancellationToken cancellationToken)
    {
        Guid tenantId;
        try
        {
            tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        }
        catch (InvalidOperationException)
        {
            return BadRequest(new { message = "Identificação do Tenant ausente no cabeçalho X-Tenant-Id." });
        }

        var tenant = await _dbContext.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        if (tenant == null)
        {
            return NotFound(new { message = "Tenant não encontrado." });
        }

        // Get the latest block/suspension Reason from audit events
        var lastStatusChangeEvent = await _dbContext.AuditEvents
            .AsNoTracking()
            .Where(e => e.TenantId == tenantId && e.Action == "TENANT_STATUS_CHANGED")
            .OrderByDescending(e => e.OccurredAt)
            .FirstOrDefaultAsync(cancellationToken);

        string reason = "Nenhuma justificativa administrativa cadastrada.";
        if (lastStatusChangeEvent?.Metadata != null)
        {
            try
            {
                var doc = JsonDocument.Parse(lastStatusChangeEvent.Metadata);
                if (doc.RootElement.TryGetProperty("Reason", out var reasonProp))
                {
                    reason = reasonProp.GetString() ?? reason;
                }
            }
            catch
            {
                // Fallback if metadata is not valid JSON
            }
        }

        return Ok(new
        {
            tenantId = tenant.Id,
            name = tenant.Name,
            status = tenant.Status,
            subscriptionStatus = tenant.SubscriptionStatus,
            planCode = tenant.PlanCode,
            trialEndsAt = tenant.TrialEndsAt,
            nextBillingAt = tenant.NextBillingAt,
            blockReason = reason,
            occurredAt = lastStatusChangeEvent?.OccurredAt
        });
    }
}
