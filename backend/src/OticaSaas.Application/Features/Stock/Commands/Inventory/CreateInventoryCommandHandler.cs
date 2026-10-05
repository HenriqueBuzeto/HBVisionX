using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using OticaSaas.Domain.Entities.Inventory;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class CreateInventoryCommandHandler : IRequestHandler<CreateInventoryCommand, Guid>
{
    private readonly AppDbContext _context;

    public CreateInventoryCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(CreateInventoryCommand request, CancellationToken cancellationToken)
    {
        var inventory = new StockInventory
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            BranchId = request.BranchId,
            WarehouseId = request.WarehouseId,
            Name = request.Name,
            PlannedDate = request.PlannedDate,
            InventoryNumber = "INV-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"), // Mock sequence for now
            Status = "DRAFT", // Or PLANNED if PlannedDate is provided
            Scope = new StockInventoryScope
            {
                TenantId = request.TenantId,
                ScopeType = request.ScopeType,
                CategoryId = request.CategoryId,
                BrandId = request.BrandId,
                ProductIds = request.ProductIds,
                IncludeItemsWithZeroBalance = request.IncludeItemsWithZeroBalance
            }
        };

        if (inventory.PlannedDate.HasValue)
        {
            inventory.Status = "PLANNED";
        }
        
        inventory.StatusHistories.Add(new StockInventoryStatusHistory
        {
            TenantId = request.TenantId,
            FromStatus = "",
            ToStatus = inventory.Status,
            Reason = "Inventory Created",
            ChangedByUserId = request.UserId
        });

        _context.StockInventories.Add(inventory);
        await _context.SaveChangesAsync(cancellationToken);

        return inventory.Id;
    }
}
