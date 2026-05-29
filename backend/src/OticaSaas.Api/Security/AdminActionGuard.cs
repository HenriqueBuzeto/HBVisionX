using Microsoft.AspNetCore.Mvc;

namespace OticaSaas.Api.Security;

public static class AdminActionGuard
{
    public static IActionResult ForbiddenFromDecision(ControllerBase controller, string permissionCode, AccessDecision? decision)
    {
        if (decision is null)
        {
            return controller.StatusCode(StatusCodes.Status403Forbidden, new AccessExceptionPayload
            {
                Code = "forbidden",
                Message = "Acesso negado.",
                Permission = permissionCode
            });
        }

        if (string.Equals(decision.Mode, "approval_required", StringComparison.OrdinalIgnoreCase))
        {
            return controller.StatusCode(StatusCodes.Status403Forbidden, new AccessExceptionPayload
            {
                Code = "approval_required",
                Message = "Ação exige aprovação gerencial.",
                Permission = permissionCode,
                Mode = decision.Mode,
                ApprovalRequired = true,
                Reason = decision.Reason
            });
        }

        if (string.Equals(decision.Mode, "limited", StringComparison.OrdinalIgnoreCase))
        {
            return controller.StatusCode(StatusCodes.Status403Forbidden, new AccessExceptionPayload
            {
                Code = "limit_exceeded",
                Message = "Ação exige limite/permissão específica.",
                Permission = permissionCode,
                Mode = decision.Mode,
                LimitValue = decision.LimitValue,
                LimitPayload = decision.LimitPayload,
                Reason = decision.Reason
            });
        }

        if (string.Equals(decision.Mode, "read_only", StringComparison.OrdinalIgnoreCase))
        {
            return controller.StatusCode(StatusCodes.Status403Forbidden, new AccessExceptionPayload
            {
                Code = "read_only",
                Message = "Seu perfil está em modo somente leitura para esta ação.",
                Permission = permissionCode,
                Mode = decision.Mode,
                Reason = decision.Reason
            });
        }

        return controller.StatusCode(StatusCodes.Status403Forbidden, new AccessExceptionPayload
        {
            Code = "forbidden",
            Message = "Acesso negado.",
            Permission = permissionCode,
            Mode = decision.Mode,
            Reason = decision.Reason
        });
    }
}
