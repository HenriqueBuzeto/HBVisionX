using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public sealed class InternalAdminUser : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Status { get; set; } = "active"; // active, blocked
    public bool MfaEnabled { get; set; }
    public string? MfaSecret { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastLoginAt { get; set; }
    
    public ICollection<InternalAdminUserPermission> UserPermissions { get; set; } = new List<InternalAdminUserPermission>();
}
