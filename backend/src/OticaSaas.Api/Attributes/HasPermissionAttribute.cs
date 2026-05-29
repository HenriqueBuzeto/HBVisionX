// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Atributo mantido para compatibilidade mas não executa validação.
// Futuramente refazer RBAC do zero com nova arquitetura.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OticaSaas.Api.Services;

namespace OticaSaas.Api.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class HasPermissionAttribute : Attribute, IAsyncAuthorizationFilter
{
    private readonly string _module;
    private readonly string _action;
    private readonly string? _resource;

    public HasPermissionAttribute(string module, string action, string? resource = null)
    {
        _module = module;
        _action = action;
        _resource = resource;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // LEGACY_RBAC - Validação de permissão desativada
        // Apenas verifica autenticação básica (userId e tenantId)
        // Skip authorization if AllowAnonymous is present
        if (context.ActionDescriptor.EndpointMetadata
            .Any(m => m is Microsoft.AspNetCore.Authorization.AllowAnonymousAttribute))
        {
            return;
        }

        var userId = context.HttpContext.User.FindFirst("sub")?.Value
                    ?? context.HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var tenantId = context.HttpContext.User.FindFirst("tenant_id")?.Value;

        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(tenantId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        // LEGACY_RBAC - Não valida mais permissões, apenas autenticação
        // Comentado: var hasPermission = await permissionService.HasPermissionAsync(...)
        // Comentado: if (!hasPermission) { context.Result = 403; }

        await Task.CompletedTask;
    }
}
