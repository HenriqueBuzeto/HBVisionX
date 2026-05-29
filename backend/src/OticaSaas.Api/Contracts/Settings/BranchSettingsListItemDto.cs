namespace OticaSaas.Api.Contracts.Settings;

public sealed class BranchSettingsListItemDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Status { get; set; }
    public string? Address { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}
