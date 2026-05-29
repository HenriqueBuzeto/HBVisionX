namespace OticaSaas.Api.Services;

public interface IPermissionService
{
    Task<bool> HasPermissionAsync(Guid userId, Guid tenantId, string module, string? resource, string action);
    Task<Dictionary<string, bool>> GetUserPermissionsAsync(Guid userId, Guid tenantId);
    Task SetUserPermissionOverrideAsync(Guid userId, Guid tenantId, Guid permissionId, bool granted, Guid grantedBy, string? reason);
}
