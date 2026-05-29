using System.Text.Json;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Api.Services;

namespace OticaSaas.Api.Security;

public sealed class AuditWriter
{
    private readonly AppDbContext _dbContext;

    public AuditWriter(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public AuditEvent Create(Guid tenantId, Guid? actorUserId, string action, string? entityType = null, Guid? entityId = null, object? metadata = null, Guid? branchId = null, string? ipAddress = null, string? source = null, object? before = null, object? after = null)
    {
        // Sanitize sensitive data before serialization
        var sanitizedBefore = AuditSanitizer.Sanitize(before);
        var sanitizedAfter = AuditSanitizer.Sanitize(after);
        var sanitizedMetadata = AuditSanitizer.Sanitize(metadata);

        return new AuditEvent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OccurredAt = DateTimeOffset.UtcNow,
            ActorUserId = actorUserId,
            BranchId = branchId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            IpAddress = ipAddress,
            Source = source,
            Before = sanitizedBefore is null ? null : JsonSerializer.Serialize(sanitizedBefore),
            After = sanitizedAfter is null ? null : JsonSerializer.Serialize(sanitizedAfter),
            Metadata = sanitizedMetadata is null ? null : JsonSerializer.Serialize(sanitizedMetadata)
        };
    }

    public async Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken)
    {
        _dbContext.AuditEvents.Add(auditEvent);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task WritePermissionChangeAsync(PermissionChangeLog change, CancellationToken cancellationToken)
    {
        _dbContext.PermissionChangeLogs.Add(change);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
