using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities.Inventory;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class StartInventoryCommandHandler : IRequestHandler<StartInventoryCommand, bool>
{
    private readonly AppDbContext _context;

    public StartInventoryCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(StartInventoryCommand request, CancellationToken cancellationToken)
    {
        var inventory = await _context.StockInventories
            .Include(x => x.Scope)
            .Include(x => x.StatusHistories)
            .FirstOrDefaultAsync(x => x.Id == request.InventoryId && x.TenantId == request.TenantId, cancellationToken);

        if (inventory == null) throw new Exception("Inventory not found.");
        InventoryStateMachine.EnsureCanStart(inventory.Status);

        // Determine current max LedgerSequence
        var maxLedgerSequence = await _context.StockMovements
            .Where(x => x.TenantId == request.TenantId)
            .MaxAsync(x => (long?)x.LedgerSequence, cancellationToken) ?? 0;

        // Take snapshot timestamp
        var snapshotAt = DateTimeOffset.UtcNow;
        inventory.SnapshotAt = snapshotAt;
        inventory.SnapshotLedgerSequence = maxLedgerSequence;
        
        // Scope logic to insert items
        var balancesQuery = _context.StockBalances
            .Where(x => x.TenantId == request.TenantId && x.BranchId == inventory.BranchId);

        if (inventory.WarehouseId.HasValue)
        {
            balancesQuery = balancesQuery.Where(x => x.WarehouseId == inventory.WarehouseId);
        }

        if (inventory.Scope.ScopeType == "CATEGORY" && inventory.Scope.CategoryId.HasValue)
        {
            balancesQuery = balancesQuery.Where(x => x.Product!.CategoryId == inventory.Scope.CategoryId);
        }
        else if (inventory.Scope.ScopeType == "BRAND" && inventory.Scope.BrandId.HasValue)
        {
            balancesQuery = balancesQuery.Where(x => x.Product!.BrandId == inventory.Scope.BrandId);
        }
        else if (inventory.Scope.ScopeType == "SPECIFIC_PRODUCTS" && inventory.Scope.ProductIds != null && inventory.Scope.ProductIds.Any())
        {
            balancesQuery = balancesQuery.Where(x => inventory.Scope.ProductIds.Contains(x.ProductId));
        }

        if (!inventory.Scope.IncludeItemsWithZeroBalance)
        {
            balancesQuery = balancesQuery.Where(x => x.PhysicalQuantity != 0);
        }

        var balances = await balancesQuery
            .Select(x => new { x.ProductId, x.ProductVariantId, x.PhysicalQuantity })
            .ToListAsync(cancellationToken);

        foreach (var balance in balances)
        {
            _context.StockInventoryItems.Add(new StockInventoryItem
            {
                TenantId = request.TenantId,
                InventoryId = inventory.Id,
                ProductId = balance.ProductId,
                ProductVariantId = balance.ProductVariantId,
                SnapshotQuantity = balance.PhysicalQuantity,
                SnapshotAt = snapshotAt,
                SnapshotLedgerSequence = maxLedgerSequence,
                IsUnexpected = false
            });
        }

        inventory.Status = "COUNTING";
        inventory.StatusHistories.Add(new StockInventoryStatusHistory
        {
            TenantId = request.TenantId,
            FromStatus = "PLANNED",
            ToStatus = "COUNTING",
            Reason = "Inventory Started (Snapshot Captured)",
            ChangedByUserId = request.UserId
        });

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
