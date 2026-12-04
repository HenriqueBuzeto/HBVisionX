using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Inventory;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Commands.Inventory;

public class CorrectInventoryCountCommandHandler : IRequestHandler<CorrectInventoryCountCommand, InventoryScanResultDto>
{
    private readonly AppDbContext _context;

    public CorrectInventoryCountCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<InventoryScanResultDto> Handle(CorrectInventoryCountCommand request, CancellationToken cancellationToken)
    {
        if (request.TargetQuantity < 0)
            throw new ArgumentException("A quantidade corrigida não pode ser negativa.", nameof(request.TargetQuantity));

        var inventory = await _context.StockInventories
            .FirstOrDefaultAsync(x => x.Id == request.InventoryId && x.TenantId == request.TenantId, cancellationToken);

        if (inventory == null)
            throw new KeyNotFoundException("Inventário não encontrado para o tenant especificado.");

        InventoryStateMachine.EnsureCanSubmitCount(inventory.Status);

        StockInventoryItem? item = null;

        if (request.InventoryItemId.HasValue)
        {
            item = await _context.StockInventoryItems
                .Include(x => x.Counts)
                .Include(x => x.Product)
                    .ThenInclude(p => p!.Brand)
                .Include(x => x.Product)
                    .ThenInclude(p => p!.Model)
                .Include(x => x.ProductVariant)
                .FirstOrDefaultAsync(x => x.Id == request.InventoryItemId.Value && x.TenantId == request.TenantId, cancellationToken);
        }
        else if (!string.IsNullOrWhiteSpace(request.Barcode))
        {
            var cleanBarcode = request.Barcode.Trim();
            // Try Barcode or Sku
            var matchedProduct = await _context.ProductBarcodes
                .Where(b => b.TenantId == request.TenantId && b.Barcode == cleanBarcode)
                .Select(b => b.ProductId)
                .FirstOrDefaultAsync(cancellationToken);

            item = await _context.StockInventoryItems
                .Include(x => x.Counts)
                .Include(x => x.Product)
                    .ThenInclude(p => p!.Brand)
                .Include(x => x.Product)
                    .ThenInclude(p => p!.Model)
                .Include(x => x.ProductVariant)
                .FirstOrDefaultAsync(x => x.InventoryId == request.InventoryId 
                                       && (x.ProductId == matchedProduct 
                                           || x.Product!.Sku == cleanBarcode 
                                           || (x.ProductVariant != null && (x.ProductVariant.Ean == cleanBarcode || x.ProductVariant.Sku == cleanBarcode))), cancellationToken);
        }

        if (item == null)
            throw new KeyNotFoundException("Item de inventário não encontrado para correção.");

        decimal previousQuantity = item.FinalCountedQuantity ?? 0m;
        int nextAttemptNumber = (item.Counts?.Count ?? 0) + 1;
        var now = DateTimeOffset.UtcNow;

        var note = string.IsNullOrWhiteSpace(request.Reason)
            ? $"Correção Manual: {previousQuantity} -> {request.TargetQuantity}"
            : $"Correção Manual: {previousQuantity} -> {request.TargetQuantity} | Motivo: {request.Reason}";

        var countRecord = new StockInventoryCount
        {
            TenantId = request.TenantId,
            InventoryItemId = item.Id,
            InventoryItem = item,
            CountNumber = nextAttemptNumber,
            CountedQuantity = request.TargetQuantity,
            CountedByUserId = request.UserId,
            CountedAt = now,
            Notes = note
        };

        _context.StockInventoryCounts.Add(countRecord);

        item.FinalCountedQuantity = request.TargetQuantity;
        item.FinalCountedAt = now;

        var audit = new AuditEvent
        {
            TenantId = request.TenantId,
            OccurredAt = now,
            ActorUserId = request.UserId,
            BranchId = inventory.BranchId,
            Action = "INVENTORY_COUNT_CORRECTION",
            EntityType = "StockInventoryItem",
            EntityId = item.Id,
            Before = JsonSerializer.Serialize(new { quantity = previousQuantity }),
            After = JsonSerializer.Serialize(new { quantity = request.TargetQuantity }),
            Metadata = JsonSerializer.Serialize(new
            {
                inventoryId = inventory.Id,
                reason = request.Reason,
                previousQuantity = previousQuantity,
                newQuantity = request.TargetQuantity
            })
        };
        _context.AuditEvents.Add(audit);

        await _context.SaveChangesAsync(cancellationToken);

        return new InventoryScanResultDto
        {
            Success = true,
            Message = "Contagem corrigida com sucesso.",
            InventoryId = inventory.Id,
            InventoryItemId = item.Id,
            ProductId = item.ProductId,
            ProductVariantId = item.ProductVariantId,
            ProductName = item.Product?.Name ?? string.Empty,
            Sku = item.ProductVariant?.Sku ?? item.Product?.Sku ?? string.Empty,
            Barcode = item.ProductVariant?.Ean ?? item.Product?.Sku ?? string.Empty,
            BrandName = item.Product?.Brand?.Name,
            ModelName = item.Product?.Model?.Name,
            Color = item.ProductVariant?.Color,
            ScannedQuantity = request.TargetQuantity - previousQuantity,
            TotalItemCountedQuantity = request.TargetQuantity,
            AttemptNumber = nextAttemptNumber,
            IsUnexpectedItem = item.IsUnexpected,
            OperationId = "CORRECTION",
            Timestamp = now
        };
    }
}
