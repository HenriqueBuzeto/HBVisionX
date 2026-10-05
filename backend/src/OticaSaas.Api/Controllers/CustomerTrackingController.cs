using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Common;
using OticaSaas.Api.Services;
using OticaSaas.Application.Services.CustomerExperience;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public/work-orders")]
public sealed class CustomerTrackingController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CustomerTimelineService _timelineService;
    private readonly AuditLogService _audit;
    private readonly PublicTrackingRateLimiter _rateLimiter;

    public CustomerTrackingController(
        AppDbContext db,
        CustomerTimelineService timelineService,
        AuditLogService audit,
        PublicTrackingRateLimiter rateLimiter)
    {
        _db = db;
        _timelineService = timelineService;
        _audit = audit;
        _rateLimiter = rateLimiter;
    }

    [HttpGet("{trackingCode}")]
    public async Task<IActionResult> GetByTrackingCode(string trackingCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(trackingCode))
        {
            return NotFound();
        }

        // Rate limiting: 10 requests per minute per IP/TrackingCode
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var rateLimitKey = $"tracking:{ip}:{trackingCode.Trim().ToLower()}";
        if (!_rateLimiter.TryConsume(rateLimitKey, 10, TimeSpan.FromMinutes(1)))
        {
            return StatusCode(429, new { error = "Muitas requisições. Tente novamente mais tarde." });
        }

        var targetCode = trackingCode.Trim().ToLower();

        var workOrders = await _db.OpticalWorkOrders
            .Include(w => w.Customer)
            .Include(w => w.Items)
            .Include(w => w.Branch)
            .Where(w => w.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var workOrder = workOrders.FirstOrDefault(w => w.TrackingCode.Equals(trackingCode, StringComparison.OrdinalIgnoreCase));

        if (workOrder == null)
        {
            return NotFound();
        }

        // Load timeline events
        var timelineEvents = await _db.OpticalWorkOrderTimelines
            .Where(t => t.OpticalWorkOrderId == workOrder.Id && t.DeletedAt == null)
            .ToListAsync(cancellationToken);

        // Mask customer name (ex: "Henrique Bastos" -> "Henrique B.")
        var customerName = workOrder.Customer?.Name;
        if (!string.IsNullOrWhiteSpace(customerName))
        {
            var parts = customerName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1)
            {
                customerName = $"{parts[0]} {parts[1][0]}.";
            }
            else if (parts.Length == 1)
            {
                customerName = parts[0];
            }
        }

        var publicTimeline = _timelineService.TranslateTimeline(timelineEvents);

        var dto = new PublicWorkOrderDto
        {
            TrackingCode = workOrder.TrackingCode,
            Status = _timelineService.TranslateStatus(workOrder.Status),
            PromisedDate = workOrder.PromisedDate,
            ExpectedDeliveryDate = workOrder.ExpectedDeliveryDate,
            CustomerName = customerName ?? "Cliente",
            BranchName = workOrder.Branch?.Name ?? "Filial",
            Items = workOrder.Items.Select(i => new PublicWorkOrderItemDto
            {
                Description = i.Description,
                Quantity = i.Quantity
            }).ToList(),
            Timeline = publicTimeline
        };

        // Audit view (Anonymous user has Guid.Empty)
        await _audit.LogAsync(
            tenantId: workOrder.TenantId,
            action: "tracking.viewed",
            entityType: "OpticalWorkOrder",
            entityId: workOrder.Id,
            actorUserId: Guid.Empty,
            branchId: workOrder.BranchId,
            before: null,
            after: new { workOrder.TrackingCode },
            cancellationToken: cancellationToken
        );

        return Ok(dto);
    }
}

public sealed class PublicWorkOrderDto
{
    public string TrackingCode { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? PromisedDate { get; set; }
    public DateTime? ExpectedDeliveryDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public System.Collections.Generic.List<PublicWorkOrderItemDto> Items { get; set; } = new();
    public System.Collections.Generic.List<PublicTimelineEventDto> Timeline { get; set; } = new();
}

public sealed class PublicWorkOrderItemDto
{
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
}
