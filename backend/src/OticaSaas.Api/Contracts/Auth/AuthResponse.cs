namespace OticaSaas.Api.Contracts.Auth;

public sealed class AuthResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public string RefreshToken { get; init; } = string.Empty;
    public int AccessTokenExpiresInSeconds { get; init; }
    public int RefreshTokenExpiresInSeconds { get; init; }
    public AuthUserDto? User { get; init; }
}

public sealed class AuthUserDto
{
    public Guid Id { get; init; }
    public Guid TenantId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool MustChangePassword { get; init; }
}
