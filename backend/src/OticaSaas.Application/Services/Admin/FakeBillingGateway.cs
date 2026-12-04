using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Admin;

public sealed class FakeBillingGateway : IBillingGateway
{
    public Task<BillingGatewayResult> CreateInvoiceAsync(
        Guid tenantId,
        decimal amount,
        DateOnly dueDate,
        string competence,
        CancellationToken cancellationToken,
        string? billingType = "PIX")
    {
        var randomId = Guid.NewGuid().ToString("N");
        return Task.FromResult(new BillingGatewayResult
        {
            ProviderInvoiceId = $"pay_fake_{randomId}",
            PaymentLinkUrl = $"https://fake-payment-gateway.com/pay/{randomId}",
            BoletoUrl = $"https://fake-payment-gateway.com/pdf/{randomId}",
            PixQrCode = "fake_qrcode_base64_string",
            PixCopyPaste = $"00020126580014br.gov.bcb.pix0136fake-pix-key-key-key-key-key5204000053039865405{amount:0.00}5802BR5913OTICASAAS_SaaS6009SAO_PAULO62070503***6304"
        });
    }

    public Task CancelInvoiceAsync(string providerInvoiceId, CancellationToken cancellationToken)
    {
        // Simulated cancellation
        return Task.CompletedTask;
    }

    public Task ApplyDiscountAsync(string providerInvoiceId, decimal discountAmount, CancellationToken cancellationToken)
    {
        // Simulated discount
        return Task.CompletedTask;
    }

    public Task ChangeDueDateAsync(string providerInvoiceId, DateOnly newDueDate, CancellationToken cancellationToken)
    {
        // Simulated due date change
        return Task.CompletedTask;
    }

    public Task SettleInvoiceManuallyAsync(string providerInvoiceId, CancellationToken cancellationToken)
    {
        // Simulated payment confirmation
        return Task.CompletedTask;
    }
}
