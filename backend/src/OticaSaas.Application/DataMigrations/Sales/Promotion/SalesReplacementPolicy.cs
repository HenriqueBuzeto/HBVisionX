using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DataMigrations.Sales.Canonical;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.DataMigrations.Sales.Promotion;

public sealed class SalesReplacementPolicy : ISalesReplacementPolicy
{
    private readonly AppDbContext _dbContext;

    public SalesReplacementPolicy(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ReplacementDecision> EvaluateReplacementAsync(
        CanonicalSaleAggregate aggregate,
        string tenantId,
        string branchId,
        string currentBusinessHash,
        CancellationToken cancellationToken)
    {
        var tenantGuid = Guid.Parse(tenantId);

        // Check tracking link
        var tracking = await _dbContext.MigrationImportedEntities
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.TenantId == tenantGuid &&
                                      m.SourceTableName == "venda" &&
                                      m.SourcePrimaryKey == aggregate.Sale.SourcePrimaryKey, cancellationToken);

        if (tracking != null)
        {
            // Compare business hashes
            var isHashEqual = tracking.ImportedHash == currentBusinessHash;
            if (isHashEqual)
            {
                return new ReplacementDecision("Skip", $"Sale already promoted with matching business hash: {currentBusinessHash}");
            }
            else
            {
                return new ReplacementDecision("Conflict", $"Business hash conflict: legada has {currentBusinessHash}, target has {tracking.ImportedHash}. Automatic update forbidden.");
            }
        }

        return new ReplacementDecision("Overwrite", "No existing import record found. Proceeding with promotion.");
    }
}
