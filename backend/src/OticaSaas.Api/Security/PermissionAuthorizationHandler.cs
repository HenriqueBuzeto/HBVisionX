// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Handler mantido para compatibilidade mas não é usado no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.

using Microsoft.AspNetCore.Authorization;

namespace OticaSaas.Api.Security;

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly PermissionEvaluator _evaluator;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PermissionAuthorizationHandler(PermissionEvaluator evaluator, IHttpContextAccessor httpContextAccessor)
    {
        _evaluator = evaluator;
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            context.Fail();
            return;
        }

        var http = _httpContextAccessor.HttpContext;
        if (http is null)
        {
            context.Fail();
            return;
        }

        Guid tenantId;
        Guid userId;

        try
        {
            tenantId = TenantUserResolver.GetTenantId(context.User, http.Request.Headers);
            userId = TenantUserResolver.GetUserId(context.User);
        }
        catch
        {
            context.Fail();
            return;
        }

        var decision = await _evaluator.EvaluateAsync(tenantId, userId, requirement.PermissionCode, http.RequestAborted);

        if (decision.Allowed)
        {
            http.Items["access.decision"] = decision;
            context.Succeed(requirement);
            return;
        }

        http.Items["access.decision"] = decision;
        context.Fail();
    }
}
