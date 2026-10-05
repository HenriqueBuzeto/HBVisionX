namespace OticaSaas.Api.Contracts.Auth;

public sealed class LoginRequest
{
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public bool RememberMe { get; init; }
    public string? CompanyCode { get; init; }
    public string? TenantSlug { get; init; }
    public Guid? TenantId { get; init; }
}

