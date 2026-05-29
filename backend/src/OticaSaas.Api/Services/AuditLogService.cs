using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public class AuditLogService
{
    private readonly AppDbContext _context;

    public AuditLogService(AppDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(
        Guid tenantId,
        string action,
        string? entityType = null,
        Guid? entityId = null,
        Guid? actorUserId = null,
        Guid? branchId = null,
        string? ipAddress = null,
        string? source = null,
        object? before = null,
        object? after = null,
        Dictionary<string, object?>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var sanitizedBefore = AuditSanitizer.Sanitize(before);
        var sanitizedAfter = AuditSanitizer.Sanitize(after);
        var sanitizedMetadata = metadata != null ? AuditSanitizer.Sanitize(metadata) : null;

        var auditEvent = new AuditEvent
        {
            TenantId = tenantId,
            OccurredAt = DateTimeOffset.UtcNow,
            ActorUserId = actorUserId,
            BranchId = branchId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            IpAddress = ipAddress,
            Source = source,
            Before = sanitizedBefore != null ? JsonSerializer.Serialize(sanitizedBefore) : null,
            After = sanitizedAfter != null ? JsonSerializer.Serialize(sanitizedAfter) : null,
            Metadata = sanitizedMetadata != null ? JsonSerializer.Serialize(sanitizedMetadata) : null
        };

        _context.AuditEvents.Add(auditEvent);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task LogChangeAsync<T>(
        Guid tenantId,
        string action,
        T? before,
        T? after,
        string entityType,
        Guid entityId,
        Guid? actorUserId = null,
        Guid? branchId = null,
        string? ipAddress = null,
        string? source = null,
        CancellationToken cancellationToken = default)
    {
        var sanitizedBefore = AuditSanitizer.Sanitize(before);
        var sanitizedAfter = AuditSanitizer.Sanitize(after);

        var auditEvent = new AuditEvent
        {
            TenantId = tenantId,
            OccurredAt = DateTimeOffset.UtcNow,
            ActorUserId = actorUserId,
            BranchId = branchId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            IpAddress = ipAddress,
            Source = source,
            Before = sanitizedBefore != null ? JsonSerializer.Serialize(sanitizedBefore) : null,
            After = sanitizedAfter != null ? JsonSerializer.Serialize(sanitizedAfter) : null
        };

        _context.AuditEvents.Add(auditEvent);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
