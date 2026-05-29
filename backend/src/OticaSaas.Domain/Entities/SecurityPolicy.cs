namespace OticaSaas.Domain.Entities;

public class SecurityPolicy
{
    public Guid TenantId { get; set; }

    public int PasswordMinLength { get; set; } = 8;
    public bool PasswordRequireUpper { get; set; }
    public bool PasswordRequireLower { get; set; }
    public bool PasswordRequireDigit { get; set; }
    public bool PasswordRequireSpecial { get; set; }
    public int? PasswordExpiryDays { get; set; }

    public int LockoutAttempts { get; set; } = 10;
    public int? SessionIdleMinutes { get; set; }
    public bool MfaRequired { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
