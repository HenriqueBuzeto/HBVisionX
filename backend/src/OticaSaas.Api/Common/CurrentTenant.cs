using Microsoft.AspNetCore.Http;
using OticaSaas.Application.Common;

namespace OticaSaas.Api.Common;

public class CurrentTenant(IHttpContextAccessor httpContextAccessor) : ICurrentTenant
{
    public Guid? TenantId
    {
        get
        {
            var user = httpContextAccessor.HttpContext?.User;
            if (user?.Identity?.IsAuthenticated != true) return null;
            return Guid.TryParse(user.FindFirst("tenant_id")?.Value, out var tenantId) && tenantId != Guid.Empty
                ? tenantId : null;
        }
    }

    // Platform identities and anonymous provisioning do not have a tenant context.
    // Tenant HTTP authorization must reject missing tenant claims independently.
    public bool IsAuthenticated => TenantId.HasValue;
}
