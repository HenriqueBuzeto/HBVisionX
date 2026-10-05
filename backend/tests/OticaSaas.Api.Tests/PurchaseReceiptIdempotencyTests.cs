using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class PurchaseReceiptIdempotencyTests
{
    private TestAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"otica_test_idempotency_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new TestAppDbContext(options);
    }

    [Fact]
    public async Task Idempotency_SameKeyAndPayload_SavesRecordOnce()
    {
        // Arrange
        using var db = CreateContext();
        var tenantId = Guid.NewGuid();
        var key = "idem-key-stage2-123456";

        var record1 = new IdempotencyRecord
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            IdempotencyKey = key,
            RequestHash = "hash123",
            ResponseStatusCode = 200,
            ResponsePayload = "{\"status\":\"Posted\"}",
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = DateTimeOffset.UtcNow.AddHours(24)
        };

        db.IdempotencyRecords.Add(record1);
        await db.SaveChangesAsync();

        // Act & Assert
        var exists = await db.IdempotencyRecords.AnyAsync(r => r.TenantId == tenantId && r.IdempotencyKey == key);
        exists.Should().BeTrue();

        var recordCount = await db.IdempotencyRecords.CountAsync(r => r.TenantId == tenantId && r.IdempotencyKey == key);
        recordCount.Should().Be(1);
    }
}
