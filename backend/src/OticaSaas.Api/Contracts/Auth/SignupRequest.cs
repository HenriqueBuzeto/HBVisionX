namespace OticaSaas.Api.Contracts.Auth;

public sealed class SignupRequest
{
    public string TenantName { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string? Phone { get; init; }
    public string Cnpj { get; init; } = string.Empty;
}
