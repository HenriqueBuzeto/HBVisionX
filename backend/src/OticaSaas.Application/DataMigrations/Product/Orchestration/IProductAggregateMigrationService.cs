using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.DataMigrations.Product.Orchestration;

public record ProductDryRunReport(
    int TotalRead,
    int Valid,
    int Invalid,
    int Duplicate,
    int Quarantine,
    string? FirstErrorMessage,
    string? FirstErrorStack);

public record ProductImportResult(
    bool Success,
    int ImportedCount,
    string Message);

public interface IProductAggregateMigrationService
{
    Task<ProductDryRunReport> ExecuteDryRunAsync(
        Guid migrationJobId,
        string connectionString,
        int? limit,
        CancellationToken cancellationToken);

    Task<ProductImportResult> ExecuteImportAsync(
        Guid migrationJobId,
        string connectionString,
        bool replaceExisting,
        int? limit,
        CancellationToken cancellationToken);
}
