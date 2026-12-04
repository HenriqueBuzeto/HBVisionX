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

public class ScanInventoryBarcodeCommandHandler : IRequestHandler<ScanInventoryBarcodeCommand, InventoryScanResultDto>
{
    private readonly AppDbContext _context;

    public ScanInventoryBarcodeCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<InventoryScanResultDto> Handle(ScanInventoryBarcodeCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Barcode))
            throw new ArgumentException("Código de barras não pode ser vazio.", nameof(request.Barcode));

        var cleanBarcode = request.Barcode.Trim();
        var quantity = request.Quantity <= 0 ? 1 : request.Quantity;

        var inventory = await _context.StockInventories
            .FirstOrDefaultAsync(x => x.Id == request.InventoryId && x.TenantId == request.TenantId, cancellationToken);

        if (inventory == null)
            throw new KeyNotFoundException("Inventário não encontrado para o tenant especificado.");

        InventoryStateMachine.EnsureCanSubmitCount(inventory.Status);

        // 1. Resolve product and variant by Barcode, Sku or Ean
        Guid? resolvedProductId = null;
        Guid? resolvedVariantId = null;
        string resolvedSku = cleanBarcode;
        string resolvedProductName = string.Empty;
        string? brandName = null;
        string? modelName = null;
        string? color = null;

        // Try direct ProductBarcode match
        var pb = await _context.ProductBarcodes
            .Include(b => b.Product)
                .ThenInclude(p => p!.Brand)
            .Include(b => b.Product)
                .ThenInclude(p => p!.Model)
            .FirstOrDefaultAsync(b => b.TenantId == request.TenantId && b.Barcode == cleanBarcode, cancellationToken);

        if (pb != null && pb.Product != null)
        {
            resolvedProductId = pb.ProductId;
            resolvedVariantId = pb.ProductVariantId;
            resolvedProductName = pb.Product.Name;
            resolvedSku = pb.Product.Sku ?? cleanBarcode;
            brandName = pb.Product.Brand?.Name;
            modelName = pb.Product.Model?.Name;
        }

        // Try ProductVariant Ean or Sku match if not found
        if (resolvedProductId == null)
        {
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                    .ThenInclude(p => p!.Brand)
                .Include(v => v.Product)
                    .ThenInclude(p => p!.Model)
                .FirstOrDefaultAsync(v => v.TenantId == request.TenantId && (v.Ean == cleanBarcode || v.Sku == cleanBarcode), cancellationToken);

            if (variant != null && variant.Product != null)
            {
                resolvedProductId = variant.ProductId;
                resolvedVariantId = variant.Id;
                resolvedProductName = variant.Product.Name;
                resolvedSku = variant.Sku;
                color = variant.Color;
                brandName = variant.Product.Brand?.Name;
                modelName = variant.Product.Model?.Name;
            }
        }

        // Try Product Sku directly if not found
        if (resolvedProductId == null)
        {
            var product = await _context.Products
                .Include(p => p.Brand)
                .Include(p => p.Model)
                .FirstOrDefaultAsync(p => p.TenantId == request.TenantId && p.Sku == cleanBarcode, cancellationToken);

            if (product != null)
            {
                resolvedProductId = product.Id;
                resolvedProductName = product.Name;
                resolvedSku = product.Sku ?? cleanBarcode;
                brandName = product.Brand?.Name;
                modelName = product.Model?.Name;
            }
        }

        if (resolvedProductId == null)
        {
            throw new KeyNotFoundException($"Produto não encontrado para o código '{cleanBarcode}'.");
        }

        // 2. Fetch or create StockInventoryItem
        var item = await _context.StockInventoryItems
            .Include(x => x.Counts)
            .FirstOrDefaultAsync(x => x.InventoryId == request.InventoryId 
                                   && x.ProductId == resolvedProductId.Value 
                                   && x.ProductVariantId == resolvedVariantId, cancellationToken);

        bool isUnexpected = false;
        if (item == null)
        {
            isUnexpected = true;
            item = new StockInventoryItem
            {
                TenantId = request.TenantId,
                InventoryId = request.InventoryId,
                ProductId = resolvedProductId.Value,
                ProductVariantId = resolvedVariantId,
                SnapshotQuantity = 0,
                SnapshotAt = inventory.SnapshotAt,
                SnapshotLedgerSequence = inventory.SnapshotLedgerSequence,
                IsUnexpected = true
            };
            _context.StockInventoryItems.Add(item);
        }

        // 3. Check recount rules if applicable
        if (inventory.Status == InventoryStateMachine.StatusRecountRequired && item.Counts != null && item.Counts.Any())
        {
            var lastCount = item.Counts.OrderBy(c => c.CountNumber).LastOrDefault();
            if (lastCount != null && lastCount.CountedByUserId == request.UserId)
            {
                throw new InvalidOperationException("O mesmo operador não pode executar a recontagem de divergência.");
            }
        }

        // 4. Calculate accumulated count (incremental barcode scanning)
        decimal currentAccumulated = item.FinalCountedQuantity ?? 0m;
        decimal newTotal = currentAccumulated + quantity;

        int attemptNumber = (item.Counts?.Count ?? 0) + 1;
        var now = DateTimeOffset.UtcNow;

        var note = string.IsNullOrWhiteSpace(request.Notes)
            ? $"Scanner Bip: +{quantity} (Total: {newTotal}) | Op: {request.OperationId ?? "N/A"}"
            : $"{request.Notes} | Op: {request.OperationId ?? "N/A"}";

        var countRecord = new StockInventoryCount
        {
            TenantId = request.TenantId,
            InventoryItemId = item.Id,
            InventoryItem = item,
            CountNumber = attemptNumber,
            CountedQuantity = newTotal,
            CountedByUserId = request.UserId,
            CountedAt = now,
            Notes = note
        };

        _context.StockInventoryCounts.Add(countRecord);

        item.FinalCountedQuantity = newTotal;
        item.FinalCountedAt = now;

        // 5. Append Audit Event for auditability
        var audit = new AuditEvent
        {
            TenantId = request.TenantId,
            OccurredAt = now,
            ActorUserId = request.UserId,
            BranchId = inventory.BranchId,
            Action = "INVENTORY_SCAN_COUNT",
            EntityType = "StockInventoryItem",
            EntityId = item.Id,
            Before = JsonSerializer.Serialize(new { quantity = currentAccumulated }),
            After = JsonSerializer.Serialize(new { quantity = newTotal }),
            Metadata = JsonSerializer.Serialize(new
            {
                inventoryId = inventory.Id,
                barcode = cleanBarcode,
                scannedQuantity = quantity,
                totalCounted = newTotal,
                operationId = request.OperationId,
                isUnexpected = isUnexpected
            })
        };
        _context.AuditEvents.Add(audit);

        await _context.SaveChangesAsync(cancellationToken);

        return new InventoryScanResultDto
        {
            Success = true,
            Message = "Contagem registrada com sucesso.",
            InventoryId = inventory.Id,
            InventoryItemId = item.Id,
            ProductId = resolvedProductId.Value,
            ProductVariantId = resolvedVariantId,
            ProductName = resolvedProductName,
            Sku = resolvedSku,
            Barcode = cleanBarcode,
            BrandName = brandName,
            ModelName = modelName,
            Color = color,
            ScannedQuantity = quantity,
            TotalItemCountedQuantity = newTotal,
            AttemptNumber = attemptNumber,
            IsUnexpectedItem = isUnexpected,
            OperationId = request.OperationId,
            Timestamp = now
        };
    }
}
