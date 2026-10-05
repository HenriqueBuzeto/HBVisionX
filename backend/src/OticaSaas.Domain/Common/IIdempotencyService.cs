namespace OticaSaas.Domain.Common;

public interface IIdempotencyService
{
    Task<(bool IsProcessed, int? StatusCode, string? Payload, string Status)> TryGetExistingResponseAsync(
        Guid tenantId,
        Guid branchId,
        string route,
        string idempotencyKey,
        string requestHash,
        CancellationToken cancellationToken);

    Task<bool> BeginProcessingAsync(
        Guid tenantId,
        Guid branchId,
        Guid userId,
        string route,
        string idempotencyKey,
        string requestHash,
        CancellationToken cancellationToken);

    Task SaveResponseAsync(
        Guid tenantId,
        Guid branchId,
        string route,
        string idempotencyKey,
        int statusCode,
        string payload,
        CancellationToken cancellationToken);

    Task MarkFailedAsync(
        Guid tenantId,
        Guid branchId,
        string route,
        string idempotencyKey,
        string errorMessage,
        CancellationToken cancellationToken);
}
