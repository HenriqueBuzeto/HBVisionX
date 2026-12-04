using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class InternalAdminAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly string? _requiredPermission;

    public InternalAdminAuthorizeAttribute(string? requiredPermission = null)
    {
        _requiredPermission = requiredPermission;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // Skip authorization if AllowAnonymous is present
        if (context.ActionDescriptor.EndpointMetadata.Any(m => m is Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute))
        {
            return;
        }

        var user = context.HttpContext.User;
        Console.WriteLine($"[AUTH DEBUG] IsAuthenticated: {user.Identity?.IsAuthenticated}");
        foreach (var claim in user.Claims)
        {
            Console.WriteLine($"[AUTH DEBUG] Claim Type: {claim.Type}, Value: {claim.Value}");
        }

        var hasScope = user.Claims.Any(c => c.Value == "internal_admin" || (c.Type == "scope" && c.Value == "internal_admin") || (c.Type == "admin" && c.Value == "true"));

        // Ensure user is authenticated and has internal_admin scope
        if (user.Identity?.IsAuthenticated != true || !hasScope)
        {
            context.Result = new ObjectResult(new { message = "Acesso exclusivo para administradores internos do SaaS." })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
            return;
        }

        // Master Owner possui bypass total sobre qualquer permissão granular
        var isMasterOwner = user.Claims.Any(c => 
            (c.Type == ClaimTypes.Role || c.Type == "role") && 
            (string.Equals(c.Value, "Master Owner", StringComparison.OrdinalIgnoreCase) || string.Equals(c.Value, "SUPER_ADMIN", StringComparison.OrdinalIgnoreCase)));

        if (isMasterOwner)
        {
            return;
        }

        // If a specific permission is required, query the DB to check
        if (!string.IsNullOrWhiteSpace(_requiredPermission))
        {
            var adminUserIdClaim = user.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value 
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(adminUserIdClaim))
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var dbContext = (AppDbContext)context.HttpContext.RequestServices.GetService(typeof(AppDbContext))!;
            var userId = Guid.Parse(adminUserIdClaim);

            var hasPermission = await dbContext.InternalAdminUserPermissions
                .AnyAsync(p => p.InternalAdminUserId == userId && 
                              (p.PermissionKey == _requiredPermission || p.PermissionKey == "ADMIN_SUPER" || p.PermissionKey == "admin.users.manage_permissions"));

            if (!hasPermission)
            {
                context.Result = new ObjectResult(new { message = $"Permissão negada. Requer chave: {_requiredPermission}" })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
            }
        }
    }
}
