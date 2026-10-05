using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Infrastructure.Persistence;

public sealed class IdempotencyService : IIdempotencyService
{
    private readonly AppDbContext _dbContext;

    public IdempotencyService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(bool IsProcessed, int? StatusCode, string? Payload, string Status)> TryGetExistingResponseAsync(
        Guid tenantId,
        Guid branchId,
        string route,
        string idempotencyKey,
        string requestHash,
        CancellationToken cancellationToken)
    {
        var record = await _dbContext.IdempotencyRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(r => 
                r.TenantId == tenantId && 
                r.BranchId == branchId && 
                r.Route == route && 
                r.IdempotencyKey == idempotencyKey, 
                cancellationToken);

        if (record == null)
        {
            return (false, null, null, "not_found");
        }

        if (record.RequestHash != requestHash)
        {
            return (false, null, null, "conflict");
        }

        if (record.Status == "processing" && record.LockedUntil > DateTimeOffset.UtcNow)
        {
            return (false, null, null, "processing");
        }

        return (record.Status == "completed", record.ResponseStatusCode, record.ResponsePayload, record.Status);
    }

    public async Task<bool> BeginProcessingAsync(
        Guid tenantId,
        Guid branchId,
        Guid userId,
        string route,
        string idempotencyKey,
        string requestHash,
        CancellationToken cancellationToken)
    {
        var existing = await _dbContext.IdempotencyRecords
            .FirstOrDefaultAsync(r => 
                r.TenantId == tenantId && 
                r.BranchId == branchId && 
                r.Route == route && 
                r.IdempotencyKey == idempotencyKey, 
                cancellationToken);

        if (existing != null)
        {
            // If it failed or expired lock, we can retry processing
            if (existing.Status == "failed" || (existing.Status == "processing" && existing.LockedUntil <= DateTimeOffset.UtcNow))
            {
                existing.Status = "processing";
                existing.RequestHash = requestHash;
                existing.LockedUntil = DateTimeOffset.UtcNow.AddMinutes(2);
                existing.UserId = userId;
                existing.CreatedAt = DateTimeOffset.UtcNow;
                existing.CompletedAt = null;
                existing.ResponsePayload = null;

                try
                {
                    await _dbContext.SaveChangesAsync(cancellationToken);
                    return true;
                }
                catch (DbUpdateConcurrencyException)
                {
                    return false;
                }
            }
            return false;
        }

        var record = new IdempotencyRecord
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branchId,
            UserId = userId,
            IdempotencyKey = idempotencyKey,
            Route = route,
            RequestHash = requestHash,
            Status = "processing",
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(24),
            LockedUntil = DateTimeOffset.UtcNow.AddMinutes(2)
        };

        _dbContext.IdempotencyRecords.Add(record);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // Unique key violation or concurrency issue
            return false;
        }
    }

    public async Task SaveResponseAsync(
        Guid tenantId,
        Guid branchId,
        string route,
        string idempotencyKey,
        int statusCode,
        string payload,
        CancellationToken cancellationToken)
    {
        var record = await _dbContext.IdempotencyRecords
            .FirstOrDefaultAsync(r => 
                r.TenantId == tenantId && 
                r.BranchId == branchId && 
                r.Route == route && 
                r.IdempotencyKey == idempotencyKey, 
                cancellationToken);

        if (record != null)
        {
            record.Status = "completed";
            record.ResponseStatusCode = statusCode;
            record.ResponsePayload = payload;
            record.CompletedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkFailedAsync(
        Guid tenantId,
        Guid branchId,
        string route,
        string idempotencyKey,
        string errorMessage,
        CancellationToken cancellationToken)
    {
        var record = await _dbContext.IdempotencyRecords
            .FirstOrDefaultAsync(r => 
                r.TenantId == tenantId && 
                r.BranchId == branchId && 
                r.Route == route && 
                r.IdempotencyKey == idempotencyKey, 
                cancellationToken);

        if (record != null)
        {
            record.Status = "failed";
            record.ResponsePayload = errorMessage;
            record.CompletedAt = DateTimeOffset.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
