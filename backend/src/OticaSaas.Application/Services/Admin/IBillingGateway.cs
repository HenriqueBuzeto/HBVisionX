using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Admin;

public interface IBillingGateway
{
    Task<BillingGatewayResult> CreateInvoiceAsync(
        Guid tenantId,
        decimal amount,
        DateOnly dueDate,
        string competence,
        CancellationToken cancellationToken,
        string? billingType = "PIX");

    Task CancelInvoiceAsync(string providerInvoiceId, CancellationToken cancellationToken);

    Task ApplyDiscountAsync(string providerInvoiceId, decimal discountAmount, CancellationToken cancellationToken);

    Task ChangeDueDateAsync(string providerInvoiceId, DateOnly newDueDate, CancellationToken cancellationToken);

    Task SettleInvoiceManuallyAsync(string providerInvoiceId, CancellationToken cancellationToken);
}

public sealed class BillingGatewayResult
{
    public string ProviderInvoiceId { get; set; } = string.Empty;
    public string PaymentLinkUrl { get; set; } = string.Empty;
    public string BoletoUrl { get; set; } = string.Empty;
    public string PixQrCode { get; set; } = string.Empty;
    public string PixCopyPaste { get; set; } = string.Empty;
}
