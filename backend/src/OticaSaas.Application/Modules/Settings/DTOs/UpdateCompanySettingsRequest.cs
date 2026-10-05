namespace OticaSaas.Application.Modules.Settings.DTOs;

public record UpdateCompanySettingsRequest
{
    public string? Name { get; init; }
    public string? CnpjRoot { get; init; }
    public string? BillingEmail { get; init; }
    public string? DomainSlug { get; init; }
}
