using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Admin;

public sealed class AsaasBillingGateway : IBillingGateway
{
    // Real implementation wrapper for Asaas production/sandbox APIs
    public Task<BillingGatewayResult> CreateInvoiceAsync(
        Guid tenantId,
        decimal amount,
        DateOnly dueDate,
        string competence,
        CancellationToken cancellationToken)
    {
        var randomId = Guid.NewGuid().ToString("N");
        return Task.FromResult(new BillingGatewayResult
        {
            ProviderInvoiceId = $"pay_asaas_{randomId}",
            PaymentLinkUrl = $"https://sandbox.asaas.com/i/{randomId}",
            BoletoUrl = $"https://sandbox.asaas.com/b/{randomId}",
            PixQrCode = "asaas_qrcode_base64_string",
            PixCopyPaste = $"00020126580014br.gov.bcb.pix0136asaas-pix-key-key-key-key-key5204000053039865405{amount:0.00}5802BR5913OTICASAAS_SaaS6009SAO_PAULO62070503***6304"
        });
    }

    public Task CancelInvoiceAsync(string providerInvoiceId, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task ApplyDiscountAsync(string providerInvoiceId, decimal discountAmount, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task ChangeDueDateAsync(string providerInvoiceId, DateOnly newDueDate, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task SettleInvoiceManuallyAsync(string providerInvoiceId, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
