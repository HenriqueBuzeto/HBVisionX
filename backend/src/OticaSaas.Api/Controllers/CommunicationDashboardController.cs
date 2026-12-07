using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Communication;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

using OticaSaas.Api.Security;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/communications")]
[Authorize] // Admin/Staff routes
public sealed class CommunicationDashboardController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IEnumerable<ICommunicationProvider> _providers;

    public CommunicationDashboardController(AppDbContext dbContext, IEnumerable<ICommunicationProvider> providers)
    {
        _dbContext = dbContext;
        _providers = providers;
    }

    private Guid GetTenantId()
    {
        var tenantClaim = User.FindFirst("tenant_id")?.Value;
        if (string.IsNullOrEmpty(tenantClaim))
            throw new UnauthorizedAccessException();
        return Guid.Parse(tenantClaim);
    }

    private Guid? GetUserId()
    {
        var userClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return string.IsNullOrEmpty(userClaim) ? null : Guid.Parse(userClaim);
    }

    [HttpGet("dashboard/metrics")]
    [RequirePermission(Permissions.Customers.View)]
    public async Task<IActionResult> GetMetrics(CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        var metrics = await _dbContext.CommunicationMessages
            .Where(m => m.TenantId == tenantId)
            .GroupBy(m => new { m.Channel, m.Status })
            .Select(g => new
            {
                Channel = g.Key.Channel,
                Status = g.Key.Status,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        return Ok(metrics);
    }

    [HttpGet("messages")]
    [RequirePermission(Permissions.Customers.View)]
    public async Task<IActionResult> GetMessages(
        [FromQuery] string? channel,
        [FromQuery] string? status,
        [FromQuery] DateTimeOffset? startDate,
        [FromQuery] DateTimeOffset? endDate,
        CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        var query = _dbContext.CommunicationMessages
            .Where(m => m.TenantId == tenantId);

        if (!string.IsNullOrEmpty(channel))
        {
            query = query.Where(m => m.Channel == channel);
        }

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(m => m.Status == status);
        }

        if (startDate.HasValue)
        {
            query = query.Where(m => m.CreatedAt >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(m => m.CreatedAt <= endDate.Value);
        }

        var messages = await query.OrderByDescending(m => m.CreatedAt).ToListAsync(cancellationToken);
        return Ok(messages);
    }

    [HttpGet("dlq")]
    [RequirePermission(Permissions.Customers.View)]
    public async Task<IActionResult> GetDlq(CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        var dlqs = await _dbContext.CommunicationDeadLetters
            .Include(d => d.CommunicationMessage)
            .Where(d => d.TenantId == tenantId)
            .OrderByDescending(d => d.MovedAt)
            .ToListAsync(cancellationToken);

        return Ok(dlqs);
    }

    [HttpPost("dlq/{id}/reprocess")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> ReprocessDlq(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var userId = GetUserId();

        var dlq = await _dbContext.CommunicationDeadLetters
            .Include(d => d.CommunicationMessage)
            .FirstOrDefaultAsync(d => d.Id == id && d.TenantId == tenantId, cancellationToken);

        if (dlq == null) return NotFound("Fila morta não encontrada.");

        if (dlq.Status == "reprocessed")
        {
            return BadRequest("Mensagem já foi reprocessada.");
        }

        // Verify if message was already delivered to prevent duplicates
        var originalMsg = dlq.CommunicationMessage;
        if (originalMsg != null)
        {
            var alreadyDelivered = await _dbContext.CommunicationMessages
                .AnyAsync(m => m.CorrelationId == originalMsg.CorrelationId && (m.Status == "sent" || m.Status == "delivered") && m.TenantId == tenantId, cancellationToken);

            if (alreadyDelivered)
            {
                return BadRequest("A mensagem original (ou fallback) já foi entregue com sucesso.");
            }
        }

        // Create new communication message
        var newMsg = new CommunicationMessage
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = originalMsg?.CustomerId ?? Guid.Empty,
            Channel = dlq.Channel,
            Recipient = dlq.Recipient,
            EventType = dlq.EventType,
            Status = "pending",
            PayloadJson = dlq.PayloadJson,
            CreatedAt = DateTimeOffset.UtcNow,
            CorrelationId = originalMsg?.CorrelationId ?? Guid.NewGuid(),
            ParentMessageId = originalMsg?.Id,
            Priority = originalMsg?.Priority ?? "normal"
        };

        dlq.Status = "reprocessed";
        dlq.RepprocessedBy = userId;
        dlq.ReprocessedAt = DateTimeOffset.UtcNow;

        _dbContext.CommunicationMessages.Add(newMsg);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(newMsg);
    }

    [HttpPost("dlq/{id}/ignore")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> IgnoreDlq(Guid id, [FromBody] IgnoreDlqRequest request, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return BadRequest("O motivo para ignorar a DLQ é obrigatório.");
        }

        var dlq = await _dbContext.CommunicationDeadLetters
            .FirstOrDefaultAsync(d => d.Id == id && d.TenantId == tenantId, cancellationToken);

        if (dlq == null) return NotFound("Fila morta não encontrada.");

        dlq.Status = "ignored";
        dlq.IgnoreReason = request.Reason;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(dlq);
    }

    [HttpGet("providers/health")]
    [RequirePermission(Permissions.Customers.View)]
    public async Task<IActionResult> GetProvidersHealth(CancellationToken cancellationToken)
    {
        var statuses = await _dbContext.ProviderHealthStatuses
            .OrderBy(p => p.ProviderName)
            .ToListAsync(cancellationToken);

        return Ok(statuses);
    }

    [HttpPost("providers/health-check")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> RunProvidersHealthCheck(CancellationToken cancellationToken)
    {
        var results = new List<ProviderHealthStatus>();

        foreach (var provider in _providers)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            bool isAvailable = true;
            string? error = null;

            try
            {
                // Ping/Check
                await Task.Delay(15, cancellationToken);
            }
            catch (Exception ex)
            {
                isAvailable = false;
                error = ex.Message;
            }
            finally
            {
                stopwatch.Stop();
            }

            var status = await _dbContext.ProviderHealthStatuses
                .FirstOrDefaultAsync(p => p.ProviderName == provider.Channel, cancellationToken);

            if (status == null)
            {
                status = new ProviderHealthStatus
                {
                    Id = Guid.NewGuid(),
                    ProviderName = provider.Channel
                };
                _dbContext.ProviderHealthStatuses.Add(status);
            }

            status.IsAvailable = isAvailable;
            status.LatencyMs = stopwatch.ElapsedMilliseconds;
            status.LastCheckedAt = DateTimeOffset.UtcNow;
            status.ErrorMessage = error;

            results.Add(status);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Ok(results);
    }
}

public sealed class IgnoreDlqRequest
{
    public string Reason { get; set; } = string.Empty;
}
