// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Middleware mantido para compatibilidade mas não é usado no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.

using System.Security.Claims;
using OticaSaas.Api.Services;

namespace OticaSaas.Api.Middleware;

public class PermissionMiddleware
{
    private readonly RequestDelegate _next;

    public PermissionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IPermissionService permissionService)
    {
        var userIdClaim = context.User.FindFirst("sub")?.Value;
        var tenantIdClaim = context.User.FindFirst("tenant_id")?.Value;

        if (!string.IsNullOrEmpty(userIdClaim) && !string.IsNullOrEmpty(tenantIdClaim))
        {
            try
            {
                var userId = Guid.Parse(userIdClaim);
                var tenantId = Guid.Parse(tenantIdClaim);

                var permissions = await permissionService.GetUserPermissionsAsync(userId, tenantId);

                // Adicionar permissões como claims no contexto
                var claims = permissions
                    .Where(p => p.Value)
                    .Select(p => new Claim("permission", p.Key));

                var identity = new ClaimsIdentity(claims);
                context.User.AddIdentity(identity);
            }
            catch (Exception)
            {
                // Se falhar, continuar sem permissões adicionais
            }
        }

        await _next(context);
    }
}
