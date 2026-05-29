// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Policy provider mantido para compatibilidade mas não é usado no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.

using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace OticaSaas.Api.Security;

public sealed class PermissionPolicyProvider : IAuthorizationPolicyProvider
{
    public const string PolicyPrefix = "perm:";

    private readonly DefaultAuthorizationPolicyProvider _fallback;

    public PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    {
        _fallback = new DefaultAuthorizationPolicyProvider(options);
    }

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!string.IsNullOrWhiteSpace(policyName) && policyName.StartsWith(PolicyPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var code = policyName.Substring(PolicyPrefix.Length).Trim();
            if (!string.IsNullOrWhiteSpace(code))
            {
                var policy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddRequirements(new PermissionRequirement(code))
                    .Build();

                return Task.FromResult<AuthorizationPolicy?>(policy);
            }
        }

        return _fallback.GetPolicyAsync(policyName);
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _fallback.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallback.GetFallbackPolicyAsync();
}
