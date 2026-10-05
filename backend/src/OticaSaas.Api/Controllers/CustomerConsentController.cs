using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Services;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common;
using AppCustomerConsentService = OticaSaas.Application.Services.CustomerConsentService;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Api.Security;
using System.Text.Json;
using System.Linq;
using OticaSaas.Application.Services;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/lgpd/consent")]
public sealed class CustomerConsentController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly AppCustomerConsentService _consentService;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentTenant _currentTenant;
    private readonly AuditWriter _auditWriter;

    public CustomerConsentController(
        AppDbContext dbContext,
        AppCustomerConsentService consentService,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        AuditWriter auditWriter)
    {
        _dbContext = dbContext;
        _consentService = consentService;
        _currentUser = currentUser;
        _currentTenant = currentTenant;
        _auditWriter = auditWriter;
    }

    [HttpGet("{customerId}")]
    public async Task<IActionResult> GetConsent(Guid customerId, CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.Request.Headers["X-Correlation-ID"].ToString();
        if (string.IsNullOrEmpty(correlationId)) correlationId = Guid.NewGuid().ToString();

        var tenantId = _currentTenant.TenantId;
        if (tenantId == null)
            return Unauthorized("Tenant não autenticado");

        if (!_currentUser.HasPermission("lgpd.export") && !_currentUser.HasPermission("customers.sensitive.read"))
        {
            await LogAuditAsync(tenantId.Value, customerId, "CONSENT_DENIED", "Acesso negado ao ler consentimento do cliente", correlationId, null, null, "Falta de permissão", cancellationToken);
            return Forbid();
        }

        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
            return NotFound("Cliente não encontrado");

        var consents = await _dbContext.CustomerConsents
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CustomerId == customerId)
            .ToListAsync(cancellationToken);

        var consent = consents.FirstOrDefault();

        var result = new
        {
            AcceptsWhatsapp = consent?.AcceptsWhatsapp ?? false,
            AcceptsEmail = consent?.AcceptsEmail ?? false,
            AcceptsSms = consent?.AcceptsSms ?? false,
            AcceptsMarketing = consent?.AcceptsMarketing ?? false,
            AcceptsPostSaleTransactional = consent?.AcceptsPostSaleTransactional ?? false,
            OptOutGeneral = consent?.OptOutGeneral ?? false,
            ConsentDate = consent?.CreatedAt ?? DateTimeOffset.UtcNow,
            ConsentSource = consent?.ConsentSource ?? "default",
            ConsentIpAddress = consent?.ConsentIpAddress,
            ConsentUserAgent = consent?.ConsentUserAgent
        };

        await LogAuditAsync(tenantId.Value, customerId, "CONSENT_READ", "Leitura de consentimento realizada", correlationId, null, null, null, cancellationToken);

        return Ok(result);
    }

    [HttpPost("{customerId}")]
    public async Task<IActionResult> UpdateConsent(Guid customerId, [FromBody] UpdateConsentRequest request, CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.Request.Headers["X-Correlation-ID"].ToString();
        if (string.IsNullOrEmpty(correlationId)) correlationId = Guid.NewGuid().ToString();

        var tenantId = _currentTenant.TenantId;
        if (tenantId == null)
            return Unauthorized("Tenant não autenticado");

        if (!_currentUser.HasPermission("lgpd.anonymize") && !_currentUser.HasPermission("customers.write"))
        {
            await LogAuditAsync(tenantId.Value, customerId, "CONSENT_DENIED", "Acesso negado ao atualizar consentimento", correlationId, null, null, "Falta de permissão", cancellationToken);
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.ChangeReason))
        {
            return BadRequest("Justificativa (ChangeReason) obrigatória para alterações manuais de consentimento.");
        }

        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
            return NotFound("Cliente não encontrado");

        if (customer.IsAnonymized)
            return BadRequest("Não é possível alterar consentimento de um cliente anonimizado.");

        var oldConsents = await _dbContext.CustomerConsents
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CustomerId == customerId)
            .ToListAsync(cancellationToken);

        var consent = oldConsents.FirstOrDefault();

        var oldValues = JsonSerializer.Serialize(new
        {
            AcceptsWhatsapp = consent?.AcceptsWhatsapp ?? false,
            AcceptsEmail = consent?.AcceptsEmail ?? false,
            AcceptsSms = consent?.AcceptsSms ?? false,
            AcceptsMarketing = consent?.AcceptsMarketing ?? false,
            AcceptsPostSaleTransactional = consent?.AcceptsPostSaleTransactional ?? false,
            OptOutGeneral = consent?.OptOutGeneral ?? false,
        });

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        await _consentService.UpdateConsentAsync(
            tenantId.Value,
            customerId,
            request.Channel,
            request.Accepted,
            request.Source,
            ipAddress,
            userAgent,
            request.ChangeReason,
            _currentUser.UserId,
            cancellationToken);

        var newConsents = await _dbContext.CustomerConsents
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CustomerId == customerId)
            .ToListAsync(cancellationToken);

        var newConsent = newConsents.FirstOrDefault();

        var result = new
        {
            AcceptsWhatsapp = newConsent?.AcceptsWhatsapp ?? false,
            AcceptsEmail = newConsent?.AcceptsEmail ?? false,
            AcceptsSms = newConsent?.AcceptsSms ?? false,
            AcceptsMarketing = newConsent?.AcceptsMarketing ?? false,
            AcceptsPostSaleTransactional = newConsent?.AcceptsPostSaleTransactional ?? false,
            OptOutGeneral = newConsent?.OptOutGeneral ?? false,
            ConsentDate = newConsent?.CreatedAt ?? DateTimeOffset.UtcNow,
            ConsentSource = newConsent?.ConsentSource ?? "default",
            ConsentIpAddress = newConsent?.ConsentIpAddress,
            ConsentUserAgent = newConsent?.ConsentUserAgent
        };

        var newValues = JsonSerializer.Serialize(new
        {
            result.AcceptsWhatsapp,
            result.AcceptsEmail,
            result.AcceptsSms,
            result.AcceptsMarketing,
            result.AcceptsPostSaleTransactional,
            result.OptOutGeneral
        });

        string auditAction = request.Accepted ? "CONSENT_GRANTED" : "CONSENT_REVOKED";

        await LogAuditAsync(
            tenantId.Value,
            customerId,
            auditAction,
            $"Consentimento atualizado para o canal {request.Channel}",
            correlationId,
            oldValues,
            newValues,
            request.ChangeReason,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("{customerId}/revoke-all")]
    public async Task<IActionResult> RevokeAll(Guid customerId, [FromBody] RevokeAllRequest request, CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.Request.Headers["X-Correlation-ID"].ToString();
        if (string.IsNullOrEmpty(correlationId)) correlationId = Guid.NewGuid().ToString();

        var tenantId = _currentTenant.TenantId;
        if (tenantId == null)
            return Unauthorized("Tenant não autenticado");

        if (!_currentUser.HasPermission("lgpd.anonymize") && !_currentUser.HasPermission("customers.write"))
        {
            await LogAuditAsync(tenantId.Value, customerId, "CONSENT_DENIED", "Acesso negado ao revogar todos os consentimentos", correlationId, null, null, "Falta de permissão", cancellationToken);
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(request.ChangeReason))
        {
            return BadRequest("Justificativa (ChangeReason) obrigatória para revogação total de consentimento.");
        }

        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

        if (customer == null)
            return NotFound("Cliente não encontrado");

        var oldConsents = await _dbContext.CustomerConsents
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CustomerId == customerId)
            .ToListAsync(cancellationToken);

        var consent = oldConsents.FirstOrDefault();

        var oldValues = JsonSerializer.Serialize(new
        {
            AcceptsWhatsapp = consent?.AcceptsWhatsapp ?? false,
            AcceptsEmail = consent?.AcceptsEmail ?? false,
            AcceptsSms = consent?.AcceptsSms ?? false,
            AcceptsMarketing = consent?.AcceptsMarketing ?? false,
            AcceptsPostSaleTransactional = consent?.AcceptsPostSaleTransactional ?? false,
            OptOutGeneral = consent?.OptOutGeneral ?? false,
        });

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        await _consentService.RevokeAllAsync(
            tenantId.Value,
            customerId,
            request.Source,
            ipAddress,
            userAgent,
            request.ChangeReason,
            _currentUser.UserId,
            cancellationToken);

        var newConsents = await _dbContext.CustomerConsents
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CustomerId == customerId)
            .ToListAsync(cancellationToken);

        var newConsent = newConsents.FirstOrDefault();

        var result = new
        {
            AcceptsWhatsapp = newConsent?.AcceptsWhatsapp ?? false,
            AcceptsEmail = newConsent?.AcceptsEmail ?? false,
            AcceptsSms = newConsent?.AcceptsSms ?? false,
            AcceptsMarketing = newConsent?.AcceptsMarketing ?? false,
            AcceptsPostSaleTransactional = newConsent?.AcceptsPostSaleTransactional ?? false,
            OptOutGeneral = newConsent?.OptOutGeneral ?? false,
            ConsentDate = newConsent?.CreatedAt ?? DateTimeOffset.UtcNow,
            ConsentSource = newConsent?.ConsentSource ?? "default",
            ConsentIpAddress = newConsent?.ConsentIpAddress,
            ConsentUserAgent = newConsent?.ConsentUserAgent
        };

        var newValues = JsonSerializer.Serialize(new
        {
            result.AcceptsWhatsapp,
            result.AcceptsEmail,
            result.AcceptsSms,
            result.AcceptsMarketing,
            result.AcceptsPostSaleTransactional,
            result.OptOutGeneral
        });

        await LogAuditAsync(
            tenantId.Value,
            customerId,
            "CONSENT_REVOKED",
            "Revogação total de consentimento",
            correlationId,
            oldValues,
            newValues,
            request.ChangeReason,
            cancellationToken);

        return Ok(result);
    }

    private async Task LogAuditAsync(
        Guid tenantId,
        Guid customerId,
        string action,
        string message,
        string correlationId,
        string? oldValues,
        string? newValues,
        string? Reason,
        CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        var metadata = new
        {
            CustomerId = customerId,
            CorrelationId = correlationId,
            Message = message,
            OldValues = oldValues,
            NewValues = newValues,
            Reason = Reason,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            Timestamp = DateTimeOffset.UtcNow
        };

        var auditEvent = _auditWriter.Create(
            tenantId: tenantId,
            actorUserId: _currentUser.UserId,
            action: action,
            entityType: "CustomerConsent",
            entityId: customerId,
            metadata: metadata
        );
        await _auditWriter.WriteAsync(auditEvent, cancellationToken);
    }
}

public sealed class UpdateConsentRequest
{
    public string Channel { get; set; } = string.Empty;
    public bool Accepted { get; set; }
    public string Source { get; set; } = string.Empty;
    public string ChangeReason { get; set; } = string.Empty;
}

public sealed class RevokeAllRequest
{
    public string Source { get; set; } = string.Empty;
    public string ChangeReason { get; set; } = string.Empty;
}


