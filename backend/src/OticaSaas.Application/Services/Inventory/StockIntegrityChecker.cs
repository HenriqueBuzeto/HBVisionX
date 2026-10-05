using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Inventory;

public class StockIntegrityIssue
{
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

public interface IStockIntegrityChecker
{
    Task<List<StockIntegrityIssue>> CheckIntegrityAsync(Guid tenantId, CancellationToken cancellationToken = default);
}

public class StockIntegrityChecker : IStockIntegrityChecker
{
    private readonly AppDbContext _dbContext;

    public StockIntegrityChecker(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<StockIntegrityIssue>> CheckIntegrityAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var issues = new List<StockIntegrityIssue>();

        var balances = await _dbContext.StockBalances
            .Where(b => b.TenantId == tenantId)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        // 1. NEGATIVE_BUCKET
        foreach (var b in balances)
        {
            if (b.PhysicalQuantity < 0 || b.ReservedQuantity < 0 || b.BlockedQuantity < 0 || b.QuarantineQuantity < 0)
            {
                issues.Add(new StockIntegrityIssue
                {
                    TenantId = b.TenantId,
                    BranchId = b.BranchId,
                    WarehouseId = b.WarehouseId,
                    ProductId = b.ProductId,
                    ProductVariantId = b.ProductVariantId,
                    IssueType = "NEGATIVE_BUCKET",
                    Description = $"Bucket contains negative value. P:{b.PhysicalQuantity} R:{b.ReservedQuantity} B:{b.BlockedQuantity} Q:{b.QuarantineQuantity}"
                });
            }
        }

        // 2. DUPLICATE_BALANCE
        var duplicateBalances = balances
            .GroupBy(b => new { b.TenantId, b.BranchId, b.WarehouseId, b.ProductId, b.ProductVariantId })
            .Where(g => g.Count() > 1)
            .ToList();

        foreach (var dup in duplicateBalances)
        {
            issues.Add(new StockIntegrityIssue
            {
                TenantId = dup.Key.TenantId,
                BranchId = dup.Key.BranchId,
                WarehouseId = dup.Key.WarehouseId,
                ProductId = dup.Key.ProductId,
                ProductVariantId = dup.Key.ProductVariantId,
                IssueType = "DUPLICATE_BALANCE",
                Description = $"Found {dup.Count()} identical balances for this dimension."
            });
        }

        // 3. BALANCE_MISMATCH
        var movementsAggregationSql = $@"
            SELECT 
                branch_id as BranchId, 
                warehouse_id as WarehouseId, 
                product_id as ProductId, 
                product_variant_id as ProductVariantId,
                COALESCE(SUM(physical_delta), 0) as SumPhysical,
                COALESCE(SUM(reserved_delta), 0) as SumReserved,
                COALESCE(SUM(blocked_delta), 0) as SumBlocked,
                COALESCE(SUM(quarantine_delta), 0) as SumQuarantine
            FROM stock_movements
            WHERE tenant_id = '{tenantId}'
            GROUP BY branch_id, warehouse_id, product_id, product_variant_id";

        var command = _dbContext.Database.GetDbConnection().CreateCommand();
        command.CommandText = movementsAggregationSql;
        
        await _dbContext.Database.OpenConnectionAsync(cancellationToken);
        
        var aggregatedMovements = new Dictionary<string, (decimal sumP, decimal sumR, decimal sumB, decimal sumQ)>();
        
        using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                var brId = reader.GetGuid(0);
                var whId = reader.GetGuid(1);
                var prId = reader.GetGuid(2);
                var pvId = reader.IsDBNull(3) ? (Guid?)null : reader.GetGuid(3);
                
                var p = reader.GetDecimal(4);
                var r = reader.GetDecimal(5);
                var b = reader.GetDecimal(6);
                var q = reader.GetDecimal(7);
                
                var key = $"{brId}_{whId}_{prId}_{pvId}";
                aggregatedMovements[key] = (p, r, b, q);
            }
        }
        
        await _dbContext.Database.CloseConnectionAsync();

        foreach (var b in balances)
        {
            var key = $"{b.BranchId}_{b.WarehouseId}_{b.ProductId}_{b.ProductVariantId}";
            if (aggregatedMovements.TryGetValue(key, out var agg))
            {
                if (b.PhysicalQuantity != agg.sumP || b.ReservedQuantity != agg.sumR || b.BlockedQuantity != agg.sumB || b.QuarantineQuantity != agg.sumQ)
                {
                    issues.Add(new StockIntegrityIssue
                    {
                        TenantId = b.TenantId,
                        BranchId = b.BranchId,
                        WarehouseId = b.WarehouseId,
                        ProductId = b.ProductId,
                        ProductVariantId = b.ProductVariantId,
                        IssueType = "BALANCE_MISMATCH",
                        Description = $"Ledger sum vs Balance mismatch. Balance: P{b.PhysicalQuantity}/R{b.ReservedQuantity}/B{b.BlockedQuantity}/Q{b.QuarantineQuantity}. Ledger: P{agg.sumP}/R{agg.sumR}/B{agg.sumB}/Q{agg.sumQ}."
                    });
                }
                
                aggregatedMovements.Remove(key);
            }
            else
            {
                if (b.PhysicalQuantity != 0 || b.ReservedQuantity != 0 || b.BlockedQuantity != 0 || b.QuarantineQuantity != 0)
                {
                    issues.Add(new StockIntegrityIssue
                    {
                        TenantId = b.TenantId,
                        BranchId = b.BranchId,
                        WarehouseId = b.WarehouseId,
                        ProductId = b.ProductId,
                        ProductVariantId = b.ProductVariantId,
                        IssueType = "BALANCE_MISMATCH",
                        Description = "Non-zero balance exists but no movements found."
                    });
                }
            }
        }

        // 4. ORPHAN_MOVEMENT
        foreach (var kvp in aggregatedMovements)
        {
            var agg = kvp.Value;
            if (agg.sumP != 0 || agg.sumR != 0 || agg.sumB != 0 || agg.sumQ != 0)
            {
                var parts = kvp.Key.Split('_');
                issues.Add(new StockIntegrityIssue
                {
                    TenantId = tenantId,
                    BranchId = Guid.Parse(parts[0]),
                    WarehouseId = Guid.Parse(parts[1]),
                    ProductId = Guid.Parse(parts[2]),
                    ProductVariantId = string.IsNullOrEmpty(parts[3]) ? null : Guid.Parse(parts[3]),
                    IssueType = "ORPHAN_MOVEMENT",
                    Description = "Movements sum is non-zero but no StockBalance record exists."
                });
            }
        }

        return issues;
    }
}
