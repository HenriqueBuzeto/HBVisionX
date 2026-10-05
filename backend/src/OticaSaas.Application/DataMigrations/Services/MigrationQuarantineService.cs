using System;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Abstractions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Services;

public sealed class MigrationQuarantineService : IMigrationQuarantineService
{
    private readonly AppDbContext _dbContext;

    public MigrationQuarantineService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task QuarantineAsync(MigrationQuarantineEntry entry, CancellationToken cancellationToken)
    {
        var record = new MigrationQuarantineRecord
        {
            Id = Guid.NewGuid(),
            TenantId = entry.TenantId,
            TargetBranchId = entry.BranchId,
            MigrationJobId = entry.MigrationJobId,
            DryRunId = entry.DryRunId,
            BatchId = entry.BatchId,
            SourceTableName = entry.SourceTable,
            SourcePrimaryKey = entry.SourcePrimaryKey,
            TargetEntity = entry.TargetEntity,
            TargetField = entry.TargetField,
            OriginalValueMasked = entry.OriginalValueMasked,
            TransformedValueMasked = entry.TransformedValueMasked,
            ErrorCode = entry.ErrorCode,
            ErrorMessage = entry.ErrorMessage,
            Severity = entry.Severity,
            SuggestedAction = entry.SuggestedAction,
            ResolutionStatus = "Pending",
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.MigrationQuarantineRecords.Add(record);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
