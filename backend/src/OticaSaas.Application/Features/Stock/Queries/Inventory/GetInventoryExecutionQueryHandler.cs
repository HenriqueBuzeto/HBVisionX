using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Inventory;

public class GetInventoryExecutionQueryHandler : IRequestHandler<GetInventoryExecutionQuery, InventoryExecutionDto>
{
    private readonly AppDbContext _context;

    public GetInventoryExecutionQueryHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<InventoryExecutionDto> Handle(GetInventoryExecutionQuery request, CancellationToken cancellationToken)
    {
        var inventory = await _context.StockInventories
            .Include(x => x.Items)
            .ThenInclude(x => x.Product)
            .Include(x => x.Items)
            .ThenInclude(x => x.ProductVariant)
            .FirstOrDefaultAsync(x => x.Id == request.InventoryId && x.TenantId == request.TenantId, cancellationToken);

        if (inventory == null)
            throw new Exception("Inventory not found.");

        return new InventoryExecutionDto
        {
            InventoryId = inventory.Id,
            Status = inventory.Status,
            Items = inventory.Items.Select(item => new InventoryExecutionItemDto
            {
                ItemId = item.Id,
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                ProductName = item.Product?.Name ?? "",
                Sku = item.ProductVariant?.Sku ?? item.Product?.Sku ?? "",
                Barcode = item.ProductVariant?.Ean ?? "",
                CountedQuantity = item.FinalCountedQuantity
            }).ToList()
        };
    }
}
