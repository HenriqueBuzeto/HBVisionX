using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Admin;

/// <summary>
/// Capacidades de operações financeiras suportadas pelo provedor de pagamento.
/// </summary>
[Flags]
public enum PaymentProviderCapabilities
{
    None = 0,
    PixManual = 1 << 0,
    Boleto = 1 << 1,
    CreditCardCheckout = 1 << 2,
    RecurringCard = 1 << 3,
    PixAutomatic = 1 << 4,
    Refund = 1 << 5,
    ManualSettlement = 1 << 6,
    Reconciliation = 1 << 7
}

public interface IPaymentProviderGateway : IBillingGateway
{
    string ProviderName { get; }
    PaymentProviderCapabilities Capabilities { get; }

    /// <summary>
    /// Consulta situação da cobrança diretamente no servidor do provedor (payment_check seguro).
    /// </summary>
    Task<ProviderPaymentStatusResult> CheckPaymentStatusAsync(string providerInvoiceId, CancellationToken cancellationToken);

    /// <summary>
    /// Reembolso ou estorno da cobrança.
    /// </summary>
    Task<bool> RefundPaymentAsync(string providerInvoiceId, string reason, CancellationToken cancellationToken);
}

public sealed class ProviderPaymentStatusResult
{
    public bool Success { get; set; }
    public string Status { get; set; } = "UNKNOWN"; // PENDING, RECEIVED, CONFIRMED, OVERDUE, REFUNDED
    public decimal AmountReceived { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public string? ExternalReference { get; set; }
    public string? RawPayload { get; set; }
    public string? ErrorMessage { get; set; }
}
