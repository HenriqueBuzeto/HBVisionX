using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using OticaSaas.Application.Common;

namespace OticaSaas.Api.Common;

public class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId
    {
        get
        {
            var userIdClaim = httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier);
            return Guid.TryParse(userIdClaim?.Value, out var userId) ? userId : null;
        }
    }

    public string? Email
    {
        get
        {
            return httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Email)?.Value;
        }
    }

    public bool IsAuthenticated => UserId.HasValue;

    public bool HasPermission(string permission)
    {
        return httpContextAccessor.HttpContext?.User?.HasClaim("Permission", permission) ?? false;
    }
}
