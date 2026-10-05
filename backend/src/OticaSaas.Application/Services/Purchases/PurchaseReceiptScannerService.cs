using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases;

public class PurchaseReceiptScannerService : IPurchaseReceiptScannerService
{
    private readonly AppDbContext _context;

    public PurchaseReceiptScannerService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ScanResultDto> ScanAsync(
        Guid receiptId,
        string barcode,
        decimal quantity,
        long version,
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var receipt = await _context.PurchaseReceipts
                .Include(r => r.Items)
                .FirstOrDefaultAsync(r => r.Id == receiptId, cancellationToken);

            if (receipt == null)
                throw new KeyNotFoundException("Recebimento não encontrado.");

            if (receipt.TenantId != tenantId)
                throw new UnauthorizedAccessException("Este recebimento não pertence ao Tenant correspondente.");

            if (receipt.Status != PurchaseReceiptStatus.Draft && receipt.Status != PurchaseReceiptStatus.ReadyToPost)
                throw new InvalidOperationException("Somente recebimentos em rascunho ou prontos para postagem podem ser escaneados.");

            if (receipt.Version != version)
                throw new InvalidOperationException($"Conflito de versão. Versão atual: {receipt.Version}, enviada: {version}");

            // Find product barcode
            var productBarcode = await _context.ProductBarcodes
                .FirstOrDefaultAsync(pb => pb.Barcode == barcode, cancellationToken);

            if (productBarcode == null)
                throw new KeyNotFoundException($"Código de barras '{barcode}' não cadastrado.");

            // Find item in receipt
            var item = receipt.Items.FirstOrDefault(i => i.ProductId == productBarcode.ProductId && i.ProductVariantId == productBarcode.ProductVariantId);
            if (item == null)
                throw new InvalidOperationException("Este produto não pertence a este recebimento.");

            // Determine if unit or case scan
            var isCase = barcode.EndsWith("-CX") || barcode.EndsWith("-BOX") || productBarcode.Type.ToLower() == "case" || productBarcode.Type.ToLower() == "box";
            var factor = isCase ? item.ConversionFactor : 1;
            var addedStockQty = quantity * factor;

            // Update item quantities
            item.QuantityPhysicallyReceived += quantity * (isCase ? 1 : 1 / item.ConversionFactor);
            item.QuantityInStockUnit = item.QuantityPhysicallyReceived * item.ConversionFactor;

            // Concurrency checking
            receipt.Version += 1;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new ScanResultDto
            {
                ReceiptId = receipt.Id,
                ReceiptItemId = item.Id,
                ProductId = item.ProductId,
                ProductVariantId = item.ProductVariantId,
                Barcode = barcode,
                BarcodeType = isCase ? "CASE" : "UNIT",
                ScannedQuantity = quantity,
                ConversionFactor = item.ConversionFactor,
                AddedStockQuantity = addedStockQty,
                NewPhysicalQuantity = item.QuantityInStockUnit,
                NewVersion = receipt.Version
            };
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
