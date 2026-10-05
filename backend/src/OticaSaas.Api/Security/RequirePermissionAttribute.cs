using Microsoft.AspNetCore.Authorization;

namespace OticaSaas.Api.Security;

/// <summary>
/// Atributo declarativo para proteção de endpoints com suporte a PermissionKeys canônicas.
/// Converte internamente para a política "perm:{permissionCode}".
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    public string PermissionCode { get; }

    public RequirePermissionAttribute(string permissionCode)
        : base(policy: $"perm:{permissionCode}")
    {
        PermissionCode = permissionCode;
    }
}
