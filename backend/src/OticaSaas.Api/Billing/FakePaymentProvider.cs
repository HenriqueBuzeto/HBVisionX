namespace OticaSaas.Api.Billing;

public sealed class FakePaymentProvider : IPaymentProvider
{
    public string ProviderCode => "fake";

    public Task<CreateOrGetCustomerResult> CreateOrGetCustomerAsync(CreateOrGetCustomerRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new CreateOrGetCustomerResult(true, "fake_customer", null, null));
    }

    public Task<CreateInvoiceResult> CreateInvoiceAsync(CreateInvoiceRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new CreateInvoiceResult(
            Success: true,
            ProviderInvoiceId: $"fake_{request.InvoiceId:N}",
            PaymentUrl: "https://example.com/pagar",
            BoletoUrl: "https://example.com/boleto.pdf",
            PixCopyPaste: "00020101021226880014br.gov.bcb.pix2563fake-pix-copy-paste-para-testes5204000053039865405100.905802BR5920OTICA%20SAAS%20FAKE6009SAO%20PAULO62290525fake-asaas-like-pix6304ABCD",
            ProviderStatus: "PENDING",
            ErrorMessage: null,
            ProviderPayloadJson: "{}"));
    }

    public Task<GetInvoicePaymentLinksResult> GetInvoicePaymentLinksAsync(GetInvoicePaymentLinksRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetInvoicePaymentLinksResult(
            Success: true,
            PaymentLinkUrl: "https://example.com/pagar",
            BoletoUrl: "https://example.com/boleto.pdf",
            PixCopyPaste: "00020101021226880014br.gov.bcb.pix2563fake-pix-copy-paste-para-testes5204000053039865405100.905802BR5920OTICA%20SAAS%20FAKE6009SAO%20PAULO62290525fake-asaas-like-pix6304ABCD",
            ProviderStatus: "PENDING",
            ErrorMessage: null,
            ProviderPayloadJson: "{}"));
    }

    public Task<GetInvoiceStatusResult> GetInvoiceStatusAsync(GetInvoiceStatusRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetInvoiceStatusResult(
            Success: true,
            Status: "PENDING",
            PaidAt: null,
            ErrorMessage: null,
            ProviderPayloadJson: "{}"));
    }

    public Task<ParseWebhookResult> ParseWebhookAsync(ParseWebhookRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ParseWebhookResult(false, null, null, null, null, null, null, null, "Fake provider não processa webhooks."));
    }
}
