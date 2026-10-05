using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/communications")]
[Authorize]
public sealed class CommunicationGovernanceController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public CommunicationGovernanceController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private Guid GetTenantId()
    {
        var tenantClaim = User.FindFirst("tenant_id")?.Value;
        if (string.IsNullOrEmpty(tenantClaim))
            throw new UnauthorizedAccessException();
        return Guid.Parse(tenantClaim);
    }

    private Guid GetUserId()
    {
        var userClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userClaim))
            throw new UnauthorizedAccessException();
        return Guid.Parse(userClaim);
    }

    // ==========================================
    // 4.1F — OPERATIONAL CENTER
    // ==========================================

    [HttpGet("operational/status")]
    public async Task<IActionResult> GetOperationalStatus(CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        var pendingCount = await _dbContext.CommunicationMessages
            .CountAsync(m => m.TenantId == tenantId && (m.Status == "pending" || m.Status == "processing"), cancellationToken);

        var dlqCount = await _dbContext.CommunicationDeadLetters
            .CountAsync(d => d.TenantId == tenantId && d.Status == "open", cancellationToken);

        var alerts = new List<string>();
        // Tenant SLA Threshold
        var settings = await _dbContext.TenantCommunicationSettings
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        var threshold = 100; // default threshold
        if (pendingCount > threshold)
        {
            alerts.Add($"SLA ALERT: Fila com volume crítico ({pendingCount} pendentes).");
        }

        if (dlqCount > 0)
        {
            alerts.Add($"DLQ ALERT: Fila morta contém {dlqCount} pendentes de tratamento.");
        }

        return Ok(new
        {
            PendingCount = pendingCount,
            DlqCount = dlqCount,
            Alerts = alerts
        });
    }

    // ==========================================
    // 4.1G — ADVANCED ANALYTICS
    // ==========================================

    [HttpGet("analytics/ctr")]
    public async Task<IActionResult> GetAnalyticsCtr(CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        // Total messages sent
        var totalMessages = await _dbContext.CommunicationMessages
            .CountAsync(m => m.TenantId == tenantId && (m.Status == "sent" || m.Status == "delivered"), cancellationToken);

        var totalClicks = await _dbContext.LinkTrackings
            .Where(t => t.TenantId == tenantId)
            .SumAsync(t => (int?)t.ClickCount, cancellationToken) ?? 0;

        double ctr = totalMessages > 0 ? (double)totalClicks / totalMessages : 0.0;

        return Ok(new
        {
            TotalSent = totalMessages,
            TotalClicks = totalClicks,
            ClickThroughRate = ctr
        });
    }

    [HttpGet("/api/public/link/{token}")]
    [AllowAnonymous]
    public async Task<IActionResult> RedirectLink(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return BadRequest("Token inválido.");
        }

        var tracking = await _dbContext.LinkTrackings
            .Include(t => t.CommunicationMessage)
            .FirstOrDefaultAsync(t => t.TrackingToken == token, cancellationToken);

        if (tracking == null)
        {
            return NotFound("Link não encontrado.");
        }

        tracking.ClickCount++;
        if (tracking.FirstClickedAt == null)
        {
            tracking.FirstClickedAt = DateTimeOffset.UtcNow;
        }
        tracking.LastClickedAt = DateTimeOffset.UtcNow;

        // Increment ClickedCount in MessageAnalytics
        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var analytics = await _dbContext.MessageAnalytics
            .FirstOrDefaultAsync(a => a.TenantId == tracking.TenantId && a.RecordedDate == date && a.Channel == tracking.CommunicationMessage!.Channel && a.EventType == tracking.CommunicationMessage.EventType, cancellationToken);

        if (analytics == null)
        {
            analytics = new MessageAnalytics
            {
                Id = Guid.NewGuid(),
                TenantId = tracking.TenantId,
                Channel = tracking.CommunicationMessage!.Channel,
                EventType = tracking.CommunicationMessage.EventType,
                RecordedDate = date,
                ClickedCount = 1
            };
            _dbContext.MessageAnalytics.Add(analytics);
        }
        else
        {
            analytics.ClickedCount++;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Redirect(tracking.OriginalUrl);
    }

    // ==========================================
    // 4.1H — GOVERNANCE
    // ==========================================

    [HttpPost("campaigns")]
    public async Task<IActionResult> SubmitCampaign([FromBody] SubmitCampaignRequest request, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var userId = GetUserId();

        var campaign = new CampaignApproval
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CampaignName = request.CampaignName,
            CreatedBy = userId,
            Status = "pending"
        };

        _dbContext.CampaignApprovals.Add(campaign);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(campaign);
    }

    [HttpPost("campaigns/{id}/approve")]
    public async Task<IActionResult> ApproveCampaign(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var userId = GetUserId();

        var campaign = await _dbContext.CampaignApprovals
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken);

        if (campaign == null) return NotFound("Campanha não encontrada.");

        campaign.Status = "approved";
        campaign.ApprovedBy = userId;
        campaign.ApprovedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(campaign);
    }

    [HttpPost("campaigns/{id}/reject")]
    public async Task<IActionResult> RejectCampaign(Guid id, [FromBody] RejectCampaignRequest request, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return BadRequest("Motivo da rejeição é obrigatório.");
        }

        var campaign = await _dbContext.CampaignApprovals
            .FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken);

        if (campaign == null) return NotFound("Campanha não encontrada.");

        campaign.Status = "rejected";
        campaign.RejectionReason = request.Reason;
        campaign.ApprovedBy = userId;
        campaign.ApprovedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(campaign);
    }

    [HttpPost("templates/{id}/approve")]
    public async Task<IActionResult> ApproveTemplate(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        var template = await _dbContext.CommunicationTemplates
            .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId, cancellationToken);

        if (template == null) return NotFound("Template não encontrado.");

        template.IsApproved = true;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(template);
    }
}

public sealed class SubmitCampaignRequest
{
    public string CampaignName { get; set; } = string.Empty;
}

public sealed class RejectCampaignRequest
{
    public string Reason { get; set; } = string.Empty;
}
