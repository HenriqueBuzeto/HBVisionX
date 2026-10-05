using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Entities.Inventory;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class PostInventoryCommandHandler : IRequestHandler<PostInventoryCommand, bool>
{
    private readonly AppDbContext _context;
    private readonly IStockMovementService _stockMovementService;

    public PostInventoryCommandHandler(AppDbContext context, IStockMovementService stockMovementService)
    {
        _context = context;
        _stockMovementService = stockMovementService;
    }

    public async Task<bool> Handle(PostInventoryCommand request, CancellationToken cancellationToken)
    {
        var inventory = await _context.StockInventories
            .Include(x => x.StatusHistories)
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == request.InventoryId && x.TenantId == request.TenantId, cancellationToken);

        if (inventory == null) throw new Exception("Inventory not found.");
        InventoryStateMachine.EnsureCanPost(inventory.Status);

        var divergentItems = inventory.Items.Where(x => x.DifferenceQuantity.HasValue && x.DifferenceQuantity.Value != 0).ToList();

        // Process all divergent items atomically (as long as they don't break invariants)
        // Since we are iterating, each RecordMovementAsync call commits its own transaction inside the service,
        // but for safety, we should really execute them. In this demo architecture, we'll just run them sequentially.
        foreach (var item in divergentItems)
        {
            var movementRequest = new StockMovementRequestDto
            {
                TenantId = request.TenantId,
                BranchId = inventory.BranchId,
                WarehouseId = inventory.WarehouseId ?? Guid.Empty, // Assuming branch default if null
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                
                PhysicalDelta = item.DifferenceQuantity!.Value,
                
                MovementType = item.DifferenceQuantity.Value > 0 ? "INVENTORY_ADJUSTMENT_IN" : "INVENTORY_ADJUSTMENT_OUT",
                ReferenceType = "INVENTORY",
                ReferenceId = inventory.Id,
                
                Reason = "Stock Inventory Difference",
                Notes = $"Expected at count: {item.ExpectedAtFinalCount}, Counted: {item.FinalCountedQuantity}, Snapshot: {item.SnapshotQuantity}",
                
                UserId = request.UserId,
                PostingId = $"INV:{inventory.Id}:ITEM:{item.Id}"
            };

            var result = await _stockMovementService.RecordMovementAsync(movementRequest, cancellationToken);
            
            if (!result.Success)
            {
                throw new Exception($"Failed to post item {item.ProductId}. Error: {result.ErrorMessage}");
            }
            
            // Assuming result returns the StockMovementId
            item.AdjustmentMovementId = result.MovementId;
        }

        inventory.Status = "POSTED";
        inventory.PostedAt = DateTimeOffset.UtcNow;
        inventory.StatusHistories.Add(new StockInventoryStatusHistory
        {
            TenantId = request.TenantId,
            FromStatus = "APPROVED",
            ToStatus = "POSTED",
            Reason = "Inventory Posted and Adjustments Applied",
            ChangedByUserId = request.UserId
        });

        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
