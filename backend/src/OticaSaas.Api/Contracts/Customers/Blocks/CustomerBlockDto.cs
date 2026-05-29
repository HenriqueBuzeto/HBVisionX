namespace OticaSaas.Api.Contracts.Customers.Blocks;

public sealed class CustomerBlockDto
{
    public Guid Id { get; init; }
    public Guid CustomerId { get; init; }

    public string BlockType { get; init; } = "manual";
    public string? Reason { get; init; }
    public string Severity { get; init; } = "warning";

    public DateTimeOffset? StartsAt { get; init; }
    public DateTimeOffset? EndsAt { get; init; }

    public Guid? CreatedByUserId { get; init; }
    public Guid? ReleasedByUserId { get; init; }
    public DateTimeOffset? ReleasedAt { get; init; }

    public bool Active { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
