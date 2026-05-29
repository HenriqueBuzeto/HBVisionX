using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace OticaSaas.Api.Security;

public static class TenantUserResolver
{
    public static Guid GetUserId(ClaimsPrincipal user)
    {
        var raw = user?.Claims?.FirstOrDefault(c => string.Equals(c.Type, JwtRegisteredClaimNames.Sub, StringComparison.OrdinalIgnoreCase))?.Value;
        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = user?.Claims?.FirstOrDefault(c => string.Equals(c.Type, ClaimTypes.NameIdentifier, StringComparison.OrdinalIgnoreCase))?.Value;
        }

        if (string.IsNullOrWhiteSpace(raw))
        {
            raw = user?.Claims?.FirstOrDefault(c => string.Equals(c.Type, "user_id", StringComparison.OrdinalIgnoreCase))?.Value;
        }

        if (string.IsNullOrWhiteSpace(raw) || !Guid.TryParse(raw, out var userId))
        {
            throw new InvalidOperationException("Sessão ausente.");
        }

        return userId;
    }

    public static Guid GetTenantId(ClaimsPrincipal user, IHeaderDictionary headers)
    {
        const string tenantIdHeader = "X-Tenant-Id";
        const string tenantIdClaim = "tenant_id";

        // SECURITY: For authenticated requests, tenant MUST come from the JWT claim.
        // Headers are never trusted for tenant resolution when the user is authenticated.
        if (user?.Identity?.IsAuthenticated == true)
        {
            var claimValue = user.Claims
                .FirstOrDefault(c => string.Equals(c.Type, tenantIdClaim, StringComparison.OrdinalIgnoreCase))
                ?.Value;

            if (!string.IsNullOrWhiteSpace(claimValue) && Guid.TryParse(claimValue, out var claimTenantId))
            {
                return claimTenantId;
            }

            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "";
            if (string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase))
            {
                if (headers.TryGetValue(tenantIdHeader, out var devHeaderValue) &&
                    Guid.TryParse(devHeaderValue.FirstOrDefault(), out var tenantIdFromHeader))
                {
                    return tenantIdFromHeader;
                }
            }

            throw new InvalidOperationException("Sessão inválida: tenant_id ausente.");
        }

        // For unauthenticated requests (public endpoints / dev tooling), we still allow explicit tenant header.
        if (headers.TryGetValue(tenantIdHeader, out var headerValue) &&
            Guid.TryParse(headerValue.FirstOrDefault(), out var tenantId))
        {
            return tenantId;
        }

        throw new InvalidOperationException("Tenant não informado.");
    }
}
