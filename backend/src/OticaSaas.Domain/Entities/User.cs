namespace OticaSaas.Domain.Entities;

public class User : TenantEntity
{
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? SecondaryEmail { get; set; }
    public string? Username { get; set; }
    public string? DisplayName { get; set; }
    public string? Phone { get; set; }
    public string? Cpf { get; set; }
    public string? InternalCode { get; set; }
    public string? AvatarUrl { get; set; }

    public string? JobTitle { get; set; }
    public string? Department { get; set; }
    public Guid? PrimaryBranchId { get; set; }
    public bool IsPdvUser { get; set; } = true;
    public bool IsBackofficeUser { get; set; } = true;
    [System.Text.Json.Serialization.JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;
    public bool MustChangePassword { get; set; }
    public DateTimeOffset? PasswordExpiresAt { get; set; }
    public bool MfaEnabled { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string? PinHash { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string? SupervisorCodeHash { get; set; }
    public bool IsLocked { get; set; }
    public string? LockedReason { get; set; }
    public DateTimeOffset? LastLoginAt { get; set; }
    public int InvalidLoginAttempts { get; set; }
    public bool IsTenantDirector { get; set; }
    public int AuthRevision { get; set; } = 1;
    public string Status { get; set; } = "active";
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }

    public ICollection<UserProfile> UserProfiles { get; set; } = [];
}
