namespace OticaSaas.Api.Contracts.Auth;

public sealed class SignupV2Response
{
    public string InternalEmail { get; init; } = string.Empty;
    public string InternalEmailDomain { get; init; } = string.Empty;
    public string DomainSlug { get; init; } = string.Empty;
    public string PlanCode { get; init; } = string.Empty;
    public AuthResponse Auth { get; init; } = new();
}
