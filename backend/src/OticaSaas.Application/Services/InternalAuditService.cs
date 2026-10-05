using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services;

public interface IInternalAuditService
{
    Task LogAsync(
        Guid? adminUserId,
        string action,
        string targetEntity,
        string targetId,
        string description,
        string ipAddress,
        string userAgent,
        object? oldValues = null,
        object? newValues = null,
        CancellationToken cancellationToken = default);
}

public sealed class InternalAuditService : IInternalAuditService
{
    private readonly AppDbContext _context;

    public InternalAuditService(AppDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(
        Guid? adminUserId,
        string action,
        string targetEntity,
        string targetId,
        string description,
        string ipAddress,
        string userAgent,
        object? oldValues = null,
        object? newValues = null,
        CancellationToken cancellationToken = default)
    {
        var oldValuesJson = oldValues != null ? JsonSerializer.Serialize(oldValues) : "{}";
        var newValuesJson = newValues != null ? JsonSerializer.Serialize(newValues) : "{}";

        var auditLog = new InternalAdminAuditLog
        {
            InternalAdminUserId = adminUserId,
            Action = action,
            TargetEntity = targetEntity,
            TargetId = targetId,
            Description = description,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            OldValues = oldValuesJson,
            NewValues = newValuesJson,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _context.InternalAdminAuditLogs.Add(auditLog);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
