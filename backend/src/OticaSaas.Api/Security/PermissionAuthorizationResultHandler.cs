// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Result handler mantido para compatibilidade mas não é usado no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.

using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace OticaSaas.Api.Security;

public sealed class PermissionAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _fallback = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (!authorizeResult.Forbidden)
        {
            await _fallback.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        var requirement = policy.Requirements.OfType<PermissionRequirement>().FirstOrDefault();
        if (requirement is null)
        {
            await _fallback.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        var permissionCode = requirement.PermissionCode;
        var decision = context.Items.TryGetValue("access.decision", out var raw) ? raw as AccessDecision : null;

        if (decision is null)
        {
            var evaluator = context.RequestServices.GetService<PermissionEvaluator>();
            if (evaluator is not null)
            {
                try
                {
                    var tenantId = TenantUserResolver.GetTenantId(context.User, context.Request.Headers);
                    var userId = TenantUserResolver.GetUserId(context.User);
                    decision = await evaluator.EvaluateAsync(tenantId, userId, permissionCode, context.RequestAborted);
                }
                catch
                {
                    decision = null;
                }
            }
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json";

        AccessExceptionPayload payload;

        if (decision is null)
        {
            payload = new AccessExceptionPayload
            {
                Code = "forbidden",
                Message = "Acesso negado.",
                Permission = permissionCode
            };
        }
        else if (string.Equals(decision.Mode, "approval_required", StringComparison.OrdinalIgnoreCase))
        {
            payload = new AccessExceptionPayload
            {
                Code = "approval_required",
                Message = "Ação exige aprovação gerencial.",
                Permission = permissionCode,
                Mode = decision.Mode,
                ApprovalRequired = true,
                Reason = decision.Reason
            };
        }
        else if (string.Equals(decision.Mode, "limited", StringComparison.OrdinalIgnoreCase))
        {
            payload = new AccessExceptionPayload
            {
                Code = "limit_exceeded",
                Message = "Ação exige limite/permissão específica.",
                Permission = permissionCode,
                Mode = decision.Mode,
                LimitValue = decision.LimitValue,
                LimitPayload = decision.LimitPayload,
                Reason = decision.Reason
            };
        }
        else if (string.Equals(decision.Mode, "read_only", StringComparison.OrdinalIgnoreCase))
        {
            payload = new AccessExceptionPayload
            {
                Code = "read_only",
                Message = "Seu perfil está em modo somente leitura para esta ação.",
                Permission = permissionCode,
                Mode = decision.Mode,
                Reason = decision.Reason
            };
        }
        else
        {
            payload = new AccessExceptionPayload
            {
                Code = "forbidden",
                Message = "Acesso negado.",
                Permission = permissionCode,
                Mode = decision.Mode,
                Reason = decision.Reason
            };
        }

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
