namespace OticaSaas.Api.Contracts.Sales;

public sealed class CreateSaleDraftRequest
{
    public Guid BranchId { get; set; }
    public Guid CashSessionId { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? SellerUserId { get; set; }
    public Guid? SellerProfileId { get; set; }
    public string Type { get; set; } = "sale";
    public string? Notes { get; set; }
}
