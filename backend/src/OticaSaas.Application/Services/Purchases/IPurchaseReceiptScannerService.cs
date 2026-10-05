using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases;

public class ScanResultDto
{
    public Guid ReceiptId { get; set; }
    public Guid ReceiptItemId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? ProductVariantId { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public string BarcodeType { get; set; } = "UNIT";
    public decimal ScannedQuantity { get; set; }
    public decimal ConversionFactor { get; set; }
    public decimal AddedStockQuantity { get; set; }
    public decimal NewPhysicalQuantity { get; set; }
    public long NewVersion { get; set; }
    public List<string> Warnings { get; set; } = new();
}

public interface IPurchaseReceiptScannerService
{
    Task<ScanResultDto> ScanAsync(
        Guid receiptId,
        string barcode,
        decimal quantity,
        long version,
        Guid tenantId,
        Guid userId,
        CancellationToken cancellationToken);
}
