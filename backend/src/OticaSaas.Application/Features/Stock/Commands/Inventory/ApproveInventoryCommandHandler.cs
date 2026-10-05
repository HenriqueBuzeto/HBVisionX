using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities.Inventory;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class ApproveInventoryCommandHandler : IRequestHandler<ApproveInventoryCommand, bool>
{
    private readonly AppDbContext _context;

    public ApproveInventoryCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(ApproveInventoryCommand request, CancellationToken cancellationToken)
    {
        var inventory = await _context.StockInventories
            .Include(x => x.StatusHistories)
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == request.InventoryId && x.TenantId == request.TenantId, cancellationToken);

        if (inventory == null) throw new Exception("Inventory not found.");
        InventoryStateMachine.EnsureCanApprove(inventory.Status);

        if (inventory.Items.Any(x => !x.FinalCountedQuantity.HasValue))
        {
            throw new Exception("Cannot approve inventory with uncounted items.");
        }

        // We lock the expected amounts and differences
        foreach (var item in inventory.Items)
        {
            var movementsAfterSnapshot = await _context.StockMovements
                .Where(x => x.TenantId == request.TenantId 
                            && x.ProductId == item.ProductId 
                            && x.ProductVariantId == item.ProductVariantId
                            && x.BranchId == inventory.BranchId
                            // Warehouse logic if applicable
                            && (inventory.WarehouseId == null || x.WarehouseId == inventory.WarehouseId)
                            && x.LedgerSequence > item.SnapshotLedgerSequence
                            && x.CreatedAt <= item.FinalCountedAt) // PhysicalDelta between snapshot and count
                .SumAsync(x => x.PhysicalDelta, cancellationToken);
            
            item.ExpectedAtFinalCount = item.SnapshotQuantity + movementsAfterSnapshot;
            item.DifferenceQuantity = item.FinalCountedQuantity - item.ExpectedAtFinalCount;
        }

        var previousStatus = inventory.Status;
        inventory.Status = InventoryStateMachine.StatusApproved;
        inventory.StatusHistories.Add(new StockInventoryStatusHistory
        {
            TenantId = request.TenantId,
            FromStatus = previousStatus,
            ToStatus = InventoryStateMachine.StatusApproved,
            Reason = "Inventory Approved for Posting",
            ChangedByUserId = request.UserId
        });

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
