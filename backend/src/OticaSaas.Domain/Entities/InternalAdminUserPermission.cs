using System;

namespace OticaSaas.Domain.Entities;

public sealed class InternalAdminUserPermission : BaseEntity
{
    public Guid InternalAdminUserId { get; set; }
    public InternalAdminUser? InternalAdminUser { get; set; }
    public string PermissionKey { get; set; } = string.Empty;
}
