namespace OticaSaas.Api.Contracts.Sales;

public sealed class AddSalePaymentRequest
{
    public string Method { get; set; } = "pix";
    public decimal Amount { get; set; }
    public string? ProviderRef { get; set; }
    public string? Notes { get; set; }
}
