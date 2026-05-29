using Microsoft.AspNetCore.Http;
using OticaSaas.Application.Common;

namespace OticaSaas.Api.Common;

public class CurrentTenant(IHttpContextAccessor httpContextAccessor) : ICurrentTenant
{
    public Guid? TenantId
    {
        get
        {
            var tenantIdHeader = httpContextAccessor.HttpContext?.Request.Headers["X-Tenant-Id"].FirstOrDefault();
            return Guid.TryParse(tenantIdHeader, out var tenantId) ? tenantId : null;
        }
    }

    public bool IsAuthenticated => TenantId.HasValue;
}
