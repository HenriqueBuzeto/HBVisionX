namespace OticaSaas.Api.Billing;

public interface IPaymentProvider
{
    string ProviderCode { get; }

    Task<CreateOrGetCustomerResult> CreateOrGetCustomerAsync(CreateOrGetCustomerRequest request, CancellationToken cancellationToken);

    Task<CreateInvoiceResult> CreateInvoiceAsync(CreateInvoiceRequest request, CancellationToken cancellationToken);

    Task<GetInvoicePaymentLinksResult> GetInvoicePaymentLinksAsync(GetInvoicePaymentLinksRequest request, CancellationToken cancellationToken);

    Task<GetInvoiceStatusResult> GetInvoiceStatusAsync(GetInvoiceStatusRequest request, CancellationToken cancellationToken);

    Task<ParseWebhookResult> ParseWebhookAsync(ParseWebhookRequest request, CancellationToken cancellationToken);
}

public sealed record CreateOrGetCustomerRequest(
    Guid TenantId,
    string Name,
    string Email,
    string? Phone,
    string? CnpjRoot);

public sealed record CreateOrGetCustomerResult(
    bool Success,
    string? CustomerId,
    string? ErrorMessage,
    string? ProviderPayloadJson);

public sealed record CreateInvoiceRequest(
    Guid TenantId,
    Guid SubscriptionId,
    Guid InvoiceId,
    decimal Amount,
    string Currency,
    DateOnly DueDate,
    string Description,
    string CustomerId);

public sealed record CreateInvoiceResult(
    bool Success,
    string? ProviderInvoiceId,
    string? PaymentUrl,
    string? BoletoUrl,
    string? PixCopyPaste,
    string? ProviderStatus,
    string? ErrorMessage,
    string? ProviderPayloadJson);

public sealed record GetInvoicePaymentLinksRequest(
    Guid TenantId,
    string ProviderInvoiceId);

public sealed record GetInvoicePaymentLinksResult(
    bool Success,
    string? PaymentLinkUrl,
    string? BoletoUrl,
    string? PixCopyPaste,
    string? ProviderStatus,
    string? ErrorMessage,
    string? ProviderPayloadJson);

public sealed record GetInvoiceStatusRequest(
    Guid TenantId,
    string ProviderInvoiceId);

public sealed record GetInvoiceStatusResult(
    bool Success,
    string? Status,
    DateTimeOffset? PaidAt,
    string? ErrorMessage,
    string? ProviderPayloadJson);

public sealed record ParseWebhookRequest(
    string Provider,
    string HeadersJson,
    string BodyJson);

public sealed record ParseWebhookResult(
    bool Success,
    string? EventId,
    string? EventType,
    string? ProviderInvoiceId,
    string? ProviderPaymentId,
    string? Status,
    DateTimeOffset? PaidAt,
    decimal? Amount,
    string? ErrorMessage);
