using System;

namespace OticaSaas.Domain.Entities;

public class StockImportDiscrepancy
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? SupplierInvoiceId { get; set; }
    public Guid? PurchaseOrderItemId { get; set; }
    public Guid? ProductId { get; set; }
    public string Type { get; set; } = string.Empty; // quantity, cost, product_match
    public string ExpectedValue { get; set; } = string.Empty;
    public string ReceivedValue { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Resolved { get; set; }
    public Guid? ResolvedBy { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public SupplierInvoice? SupplierInvoice { get; set; }
    public Product? Product { get; set; }
}
