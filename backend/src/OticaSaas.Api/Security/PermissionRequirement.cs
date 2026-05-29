// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Requirement mantido para compatibilidade mas não é usado no fluxo ativo.
// Futuramente refazer RBAC do zero com nova arquitetura.

using Microsoft.AspNetCore.Authorization;

namespace OticaSaas.Api.Security;

public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public PermissionRequirement(string permissionCode)
    {
        PermissionCode = permissionCode;
    }

    public string PermissionCode { get; }
}
