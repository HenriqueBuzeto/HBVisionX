namespace OticaSaas.Application.Modules.Settings.DTOs;

public record CompanySettingsDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? CnpjRoot { get; init; }
    public string? BillingEmail { get; init; }
    public string? DomainSlug { get; init; }
    public string? InternalEmailDomain { get; init; }
    public string? PlanCode { get; init; }
    public string SubscriptionStatus { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
