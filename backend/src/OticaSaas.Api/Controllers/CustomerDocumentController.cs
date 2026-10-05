using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Common;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/public/documents")]
public sealed class CustomerDocumentController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditLogService _audit;
    private readonly PublicTrackingRateLimiter _rateLimiter;

    public CustomerDocumentController(
        AppDbContext db,
        AuditLogService audit,
        PublicTrackingRateLimiter rateLimiter)
    {
        _db = db;
        _audit = audit;
        _rateLimiter = rateLimiter;
    }

    [HttpGet("{trackingCode}/download")]
    public async Task<IActionResult> DownloadDocument(string trackingCode, [FromQuery] string type, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(trackingCode) || string.IsNullOrWhiteSpace(type))
        {
            return BadRequest(new { error = "Código de rastreamento e tipo de documento são obrigatórios." });
        }

        // Rate limiting
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var rateLimitKey = $"download:{ip}:{trackingCode.Trim().ToLower()}";
        if (!_rateLimiter.TryConsume(rateLimitKey, 5, TimeSpan.FromMinutes(1)))
        {
            return StatusCode(429, new { error = "Muitas requisições. Tente novamente mais tarde." });
        }

        var docType = type.Trim().ToLower();
        if (docType != "warranty" && docType != "delivery_receipt" && docType != "summary")
        {
            return BadRequest(new { error = "Tipo de documento não autorizado para download público." });
        }

        var targetCode = trackingCode.Trim().ToLower();
        var workOrder = await _db.OpticalWorkOrders
            .FirstOrDefaultAsync(w => w.TrackingCode.ToLower() == targetCode && w.DeletedAt == null, cancellationToken);

        if (workOrder == null)
        {
            return NotFound();
        }

        // Generate simulated file content for download
        var fileContent = $"[Documento de {docType.ToUpper()}] - OS Código {workOrder.TrackingCode}";
        var fileBytes = Encoding.UTF8.GetBytes(fileContent);
        var fileName = $"{docType}_{workOrder.TrackingCode}.txt";

        // Audit download (Anonymous user has Guid.Empty)
        await _audit.LogAsync(
            tenantId: workOrder.TenantId,
            action: "document.downloaded",
            entityType: "OpticalWorkOrder",
            entityId: workOrder.Id,
            actorUserId: Guid.Empty,
            branchId: workOrder.BranchId,
            before: null,
            after: new { workOrder.TrackingCode, DocumentType = docType },
            cancellationToken: cancellationToken
        );

        // Audit download log in database
        var downloadAudit = new DownloadAuditLog
        {
            Id = Guid.NewGuid(),
            TenantId = workOrder.TenantId,
            CustomerId = workOrder.CustomerId,
            DocumentType = docType,
            IpAddress = ip,
            UserAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown",
            DownloadedAt = DateTimeOffset.UtcNow
        };
        _db.DownloadAuditLogs.Add(downloadAudit);
        await _db.SaveChangesAsync(cancellationToken);

        return File(fileBytes, "text/plain", fileName);
    }
}
