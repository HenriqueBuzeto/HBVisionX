namespace OticaSaas.Application.Modules.Sales.DTOs;

public record SaleDto
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public Guid BranchId { get; init; }
    public Guid? CustomerId { get; init; }
    public Guid? DoctorId { get; init; }
    public Guid? SellerUserId { get; init; }
    public Guid? SellerProfileId { get; init; }
    public Guid? CashSessionId { get; init; }
    public string? SaleNumber { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public decimal SubtotalAmount { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal TotalAmount { get; init; }
    public string? Notes { get; init; }
    public DateTimeOffset? SoldAt { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }

    // Navigation properties
    public string? BranchName { get; init; }
    public string? CustomerName { get; init; }
    public string? DoctorName { get; init; }
    public string? SellerUserName { get; init; }
    public string? SellerProfileName { get; init; }
}
