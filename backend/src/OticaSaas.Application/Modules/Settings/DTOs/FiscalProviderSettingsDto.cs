namespace OticaSaas.Application.Modules.Settings.DTOs;

public record FiscalProviderSettingsDto
{
    public Guid Id { get; init; }
    public Guid BranchId { get; init; }
    public string ProviderType { get; init; } = string.Empty;
    public string? ApiKey { get; init; }
    public string? BaseUrl { get; init; }
    public string Environment { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
