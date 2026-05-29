namespace OticaSaas.Api.Contracts.Sales;

public sealed class SetSalePaymentsRequest
{
    public List<AddSalePaymentRequest> Payments { get; set; } = [];
}
