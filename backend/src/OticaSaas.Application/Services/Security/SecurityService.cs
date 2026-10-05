using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Security;

public sealed class SecurityService
{
    private readonly AppDbContext _dbContext;

    public SecurityService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private async Task<SecuritySettings> GetSettingsAsync(Guid? tenantId, CancellationToken cancellationToken)
    {
        var settings = await _dbContext.SecuritySettings
            .FirstOrDefaultAsync(s => tenantId == null ? s.TenantId == null : s.TenantId == tenantId, cancellationToken);

        if (settings == null)
        {
            settings = new SecuritySettings
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId
            };
            _dbContext.SecuritySettings.Add(settings);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        return settings;
    }

    // ==========================================
    // 1. LOCKOUT MANAGEMENT
    // ==========================================

    public async Task<bool> IsLockedOutAsync(CustomerPortalAccount account, CancellationToken cancellationToken)
    {
        if (account.LockoutEnd.HasValue && account.LockoutEnd.Value > DateTimeOffset.UtcNow)
        {
            return true;
        }
        return false;
    }

    public async Task RegisterFailedAttemptAsync(CustomerPortalAccount account, string ip, string userAgent, CancellationToken cancellationToken)
    {
        account.FailedLoginAttempts++;
        account.LastFailedLoginAt = DateTimeOffset.UtcNow;

        var settings = await GetSettingsAsync(account.TenantId, cancellationToken);
        if (account.FailedLoginAttempts >= settings.MaxFailedLoginAttempts)
        {
            account.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(settings.LockoutDurationMinutes);

            // Audit Log
            var auditEvent = new SecurityAuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = account.TenantId,
                EventName = "account_locked",
                IpAddress = ip,
                UserAgent = userAgent,
                Details = $"Conta locked out temporariamente por {settings.LockoutDurationMinutes} minutos após {account.FailedLoginAttempts} tentativas malsucedidas.",
                Severity = "warning",
                CreatedAt = DateTimeOffset.UtcNow
            };
            _dbContext.SecurityAuditEvents.Add(auditEvent);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ResetFailedAttemptsAsync(CustomerPortalAccount account, CancellationToken cancellationToken)
    {
        account.FailedLoginAttempts = 0;
        account.LockoutEnd = null;
        account.LastSuccessfulLoginAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    // ==========================================
    // 2. SESSION ANOMALY DETECTION
    // ==========================================

    public async Task<string> AssessSessionRiskAsync(
        CustomerPortalRefreshToken token,
        string newFingerprint,
        string newIp,
        string newUserAgent,
        CancellationToken cancellationToken)
    {
        var settings = await GetSettingsAsync(token.TenantId, cancellationToken);
        if (!settings.EnableSessionAnomalyDetection)
        {
            return "Low Risk";
        }

        // Travel anomaly (simulated e.g. Brazil -> Europe)
        if (settings.EnableGeoDetection && newIp.Contains("Europe") && token.IpAddress != null && !token.IpAddress.Contains("Europe"))
        {
            // Critical travel anomaly: Revoke immediately!
            token.RevokedAt = DateTimeOffset.UtcNow;
            
            var audit = new SecurityAuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = token.TenantId,
                EventName = "geo_anomaly",
                IpAddress = newIp,
                UserAgent = newUserAgent,
                Details = $"Sessão invalidada: Velocidade impossível detectada de {token.IpAddress} para {newIp}.",
                Severity = "critical",
                CreatedAt = DateTimeOffset.UtcNow
            };
            _dbContext.SecurityAuditEvents.Add(audit);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return "High Risk";
        }

        // Fingerprint anomaly
        if (settings.EnableDeviceFingerprinting && token.DeviceFingerprint != null && token.DeviceFingerprint != newFingerprint)
        {
            var audit = new SecurityAuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = token.TenantId,
                EventName = "session_anomaly",
                IpAddress = newIp,
                UserAgent = newUserAgent,
                Details = $"Aviso de segurança: Assinatura de dispositivo alterada de {token.DeviceFingerprint} para {newFingerprint}.",
                Severity = "warning",
                CreatedAt = DateTimeOffset.UtcNow
            };
            _dbContext.SecurityAuditEvents.Add(audit);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return "Medium Risk";
        }

        return "Low Risk";
    }

    // ==========================================
    // 3. PII MASKING & CLASSIFICATION
    // ==========================================

    public string MaskPiiField(string value, PiiClassification classification)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;

        switch (classification)
        {
            case PiiClassification.Restricted:
                // CPF: 123.456.789-00 -> ***.456.***-** or simple mask
                if (Regex.IsMatch(value, @"^\d{3}\.\d{3}\.\d{3}-\d{2}$"))
                {
                    return "***.***.***-**";
                }
                // Email
                if (value.Contains("@"))
                {
                    var parts = value.Split('@');
                    return parts[0].Length > 1 
                        ? $"{parts[0][0]}***@{parts[1]}" 
                        : $"***@{parts[1]}";
                }
                return "***";

            case PiiClassification.Confidential:
                // Phone numbers: (11) 99999-9999 -> *****-****
                return "*****_****";

            case PiiClassification.Internal:
            case PiiClassification.Public:
            default:
                return value;
        }
    }
}
