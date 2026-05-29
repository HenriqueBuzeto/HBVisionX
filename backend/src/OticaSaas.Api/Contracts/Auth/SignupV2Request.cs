namespace OticaSaas.Api.Contracts.Auth;

public sealed class SignupV2Request
{
    public string TradeName { get; init; } = string.Empty;
    public string LegalName { get; init; } = string.Empty;
    public string Cnpj { get; init; } = string.Empty;
    public string? StateRegistration { get; init; }
    public string? Phone { get; init; }
    public string Segment { get; init; } = "Ótica";
    public int BranchCount { get; init; } = 1;
    public string DomainSlug { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public string? Cpf { get; init; }
    public string SecondaryEmail { get; init; } = string.Empty;
    public string? Whatsapp { get; init; }
    public string? JobTitle { get; init; }

    public string Password { get; init; } = string.Empty;
    public string PlanCode { get; init; } = string.Empty;

    public bool AcceptTerms { get; init; }
}
