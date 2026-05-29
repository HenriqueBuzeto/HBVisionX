namespace OticaSaas.Api.Contracts.Sales;

public sealed class SaleDto
{
    public string Id { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;
    public string? CashSessionId { get; set; }

    public string? SaleNumber { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public string? CustomerId { get; set; }
    public string? SellerUserId { get; set; }
    public string? SellerProfileId { get; set; }

    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }

    public string? Notes { get; set; }
    public string? SoldAt { get; set; }

    public List<SaleItemDto> Items { get; set; } = [];
    public List<SalePaymentDto> Payments { get; set; } = [];
}

public sealed class SaleItemDto
{
    public string Id { get; set; } = string.Empty;
    public string? ProductId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public sealed class SalePaymentDto
{
    public string Id { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string PaidAt { get; set; } = string.Empty;
}
