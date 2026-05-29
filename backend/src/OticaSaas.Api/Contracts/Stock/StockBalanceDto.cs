namespace OticaSaas.Api.Contracts.Stock;

public sealed class StockBalanceDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public string? Barcode { get; set; }
    public string? BrandName { get; set; }
    public string? CategoryName { get; set; }

    public decimal? Price { get; set; }

    public Guid? BranchId { get; set; }
    public string? BranchName { get; set; }

    public decimal PhysicalQty { get; set; }
    public decimal ReservedQty { get; set; }
    public decimal InTransferQty { get; set; }
    public decimal InConditionalQty { get; set; }
    public decimal BlockedQty { get; set; }
    public decimal ConsignedQty { get; set; }

    public decimal AvailableQty { get; set; }

    public decimal? AverageCost { get; set; }
    public decimal? TotalValue { get; set; }

    public string Status { get; set; } = "active";
}
