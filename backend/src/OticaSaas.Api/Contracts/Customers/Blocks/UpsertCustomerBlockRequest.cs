namespace OticaSaas.Api.Contracts.Customers.Blocks;

public sealed class UpsertCustomerBlockRequest
{
    public Guid CustomerId { get; init; }

    public string BlockType { get; init; } = "manual";
    public string? Reason { get; init; }
    public string Severity { get; init; } = "warning";

    public DateTimeOffset? StartsAt { get; init; }
    public DateTimeOffset? EndsAt { get; init; }

    public bool Active { get; init; } = true;
}
