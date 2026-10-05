using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security;

public sealed class EnterprisePermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IPermissionEngine _engine;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly AppDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EnterprisePermissionAuthorizationHandler> _logger;

    public EnterprisePermissionAuthorizationHandler(
        IPermissionEngine engine,
        IHttpContextAccessor httpContextAccessor,
        AppDbContext dbContext,
        IConfiguration configuration,
        ILogger<EnterprisePermissionAuthorizationHandler> logger)
    {
        _engine = engine;
        _httpContextAccessor = httpContextAccessor;
        _dbContext = dbContext;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            context.Fail();
            return;
        }

        var http = _httpContextAccessor.HttpContext;
        if (http is null)
        {
            context.Fail();
            return;
        }

        Guid tenantId;
        Guid userId;

        try
        {
            tenantId = TenantUserResolver.GetTenantId(context.User, http.Request.Headers);
            userId = TenantUserResolver.GetUserId(context.User);
        }
        catch
        {
            context.Fail();
            return;
        }

        // Ler modo operacional centralizado: default = Shadow Mode
        var modeStr = _configuration["Security:EnforcementMode"] ?? "Shadow";
        var mode = Enum.TryParse<EnforcementMode>(modeStr, true, out var parsed) ? parsed : EnforcementMode.Shadow;

        var decision = await _engine.EvaluateAsync(tenantId, userId, requirement.PermissionCode, mode, http.RequestAborted);

        if (decision.ShadowModeWouldDeny)
        {
            _logger.LogWarning("[SHADOW_SECURITY_EVENT] Tenant {TenantId} User {UserId} would be DENIED on {Permission}. Reason: {Reason}",
                tenantId, userId, requirement.PermissionCode, decision.Reason);

            await RecordShadowAuditLogAsync(http, tenantId, userId, requirement.PermissionCode, decision.Reason);

            // Em Shadow Mode a requisição segue normalmente sem interrupção
            http.Items["access.decision"] = decision;
            context.Succeed(requirement);
            return;
        }

        if (decision.Allowed)
        {
            http.Items["access.decision"] = decision;
            context.Succeed(requirement);
            return;
        }

        // Enforced DENY
        await RecordEnforcedDenialAuditLogAsync(http, tenantId, userId, requirement.PermissionCode, decision.Reason);
        http.Items["access.decision"] = decision;
        context.Fail();
    }

    private async Task RecordShadowAuditLogAsync(HttpContext http, Guid tenantId, Guid userId, string permissionCode, string? reason)
    {
        try
        {
            var ip = http.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var userAgent = http.Request.Headers["User-Agent"].ToString();
            if (string.IsNullOrEmpty(userAgent)) userAgent = "UnknownClient";

            var correlationId = Guid.TryParse(http.TraceIdentifier, out var traceId) ? traceId : Guid.NewGuid();

            var detailsPayload = new
            {
                TenantId = tenantId,
                UserId = userId,
                PermissionKey = permissionCode,
                Endpoint = http.Request.Path.Value,
                Method = http.Request.Method,
                ReasonCode = reason ?? "WOULD_DENY_NO_PERMISSION",
                Mode = "SHADOW",
                Result = "WOULD_DENY",
                Timestamp = DateTimeOffset.UtcNow
            };

            var auditEvent = new SecurityAuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                EventName = "SHADOW_PERMISSION_DENIED",
                IpAddress = ip.Length > 45 ? ip[..45] : ip,
                UserAgent = userAgent.Length > 200 ? userAgent[..200] : userAgent,
                Details = JsonSerializer.Serialize(detailsPayload),
                Severity = "warning",
                CorrelationId = correlationId,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.SecurityAuditEvents.Add(auditEvent);
            await _dbContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[EnterprisePermissionAuthorizationHandler] Failed to persist Shadow SecurityAuditEvent for user {UserId}", userId);
        }
    }

    private async Task RecordEnforcedDenialAuditLogAsync(HttpContext http, Guid tenantId, Guid userId, string permissionCode, string? reason)
    {
        try
        {
            var ip = http.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var userAgent = http.Request.Headers["User-Agent"].ToString();
            if (string.IsNullOrEmpty(userAgent)) userAgent = "UnknownClient";

            var correlationId = Guid.TryParse(http.TraceIdentifier, out var traceId) ? traceId : Guid.NewGuid();

            var detailsPayload = new
            {
                TenantId = tenantId,
                UserId = userId,
                PermissionKey = permissionCode,
                Endpoint = http.Request.Path.Value,
                Method = http.Request.Method,
                ReasonCode = reason ?? "DENIED_BY_POLICY",
                Mode = "ENFORCED",
                Result = "DENIED",
                Timestamp = DateTimeOffset.UtcNow
            };

            var auditEvent = new SecurityAuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                EventName = "PERMISSION_DENIED",
                IpAddress = ip.Length > 45 ? ip[..45] : ip,
                UserAgent = userAgent.Length > 200 ? userAgent[..200] : userAgent,
                Details = JsonSerializer.Serialize(detailsPayload),
                Severity = "critical",
                CorrelationId = correlationId,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.SecurityAuditEvents.Add(auditEvent);
            await _dbContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[EnterprisePermissionAuthorizationHandler] Failed to persist Enforced SecurityAuditEvent for user {UserId}", userId);
        }
    }
}
