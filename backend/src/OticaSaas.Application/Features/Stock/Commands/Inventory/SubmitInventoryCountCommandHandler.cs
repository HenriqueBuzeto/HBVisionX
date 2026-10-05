using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities.Inventory;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class SubmitInventoryCountCommandHandler : IRequestHandler<SubmitInventoryCountCommand, bool>
{
    private readonly AppDbContext _context;

    public SubmitInventoryCountCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> Handle(SubmitInventoryCountCommand request, CancellationToken cancellationToken)
    {
        var inventory = await _context.StockInventories
            .FirstOrDefaultAsync(x => x.Id == request.InventoryId && x.TenantId == request.TenantId, cancellationToken);

        if (inventory == null) throw new Exception("Inventory not found.");
        InventoryStateMachine.EnsureCanSubmitCount(inventory.Status);

        StockInventoryItem? item = null;

        if (request.InventoryItemId.HasValue)
        {
            item = await _context.StockInventoryItems
                .Include(x => x.Counts)
                .FirstOrDefaultAsync(x => x.Id == request.InventoryItemId.Value, cancellationToken);
        }
        else
        {
            item = await _context.StockInventoryItems
                .Include(x => x.Counts)
                .FirstOrDefaultAsync(x => x.InventoryId == request.InventoryId 
                                        && x.ProductId == request.ProductId 
                                        && x.ProductVariantId == request.ProductVariantId, cancellationToken);
            
            if (item == null && request.IsUnexpectedItem)
            {
                // Create unexpected item snapshot
                item = new StockInventoryItem
                {
                    TenantId = request.TenantId,
                    InventoryId = request.InventoryId,
                    ProductId = request.ProductId,
                    ProductVariantId = request.ProductVariantId,
                    SnapshotQuantity = 0, // Assume 0 if we didn't know about it
                    SnapshotAt = inventory.SnapshotAt,
                    SnapshotLedgerSequence = inventory.SnapshotLedgerSequence,
                    IsUnexpected = true
                };
                _context.StockInventoryItems.Add(item);
            }
        }

        if (item == null) throw new Exception("Item not found in inventory scope.");

        if (inventory.Status == InventoryStateMachine.StatusRecountRequired && item.Counts != null && item.Counts.Any())
        {
            var previousCounts = item.Counts.OrderBy(c => c.CountNumber).ToList();
            var lastCount = previousCounts.LastOrDefault();
            // Implement distinct recount user rule if required by policy
            // For now, let's enforce it strictly as per the user's QA guidelines
            if (lastCount != null && lastCount.CountedByUserId == request.UserId)
            {
                throw new Exception("The same user cannot perform the recount. A different user is required.");
            }
        }

        int countNumber = (item.Counts?.Count ?? 0) + 1;

        var countRecord = new StockInventoryCount
        {
            TenantId = request.TenantId,
            InventoryItemId = item.Id, // Works even if item is just added, EF handles it
            InventoryItem = item,
            CountNumber = countNumber,
            CountedQuantity = request.CountedQuantity,
            CountedByUserId = request.UserId,
            CountedAt = DateTimeOffset.UtcNow,
            Notes = request.Notes
        };

        _context.StockInventoryCounts.Add(countRecord);

        // Update the item's latest values
        item.FinalCountedQuantity = request.CountedQuantity;
        item.FinalCountedAt = countRecord.CountedAt;

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
