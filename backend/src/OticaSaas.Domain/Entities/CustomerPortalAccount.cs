using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CustomerPortalAccount
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }

    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastLoginAt { get; set; }
    public bool EmailConfirmed { get; set; } = false;

    public string? PasswordResetTokenHash { get; set; }
    public DateTimeOffset? PasswordResetRequestedAt { get; set; }
    public DateTimeOffset? PasswordResetExpiresAt { get; set; }
    public string? PersonalQrCode { get; set; }

    public int FailedLoginAttempts { get; set; } = 0;
    public DateTimeOffset? LockoutEnd { get; set; }
    public DateTimeOffset? LastFailedLoginAt { get; set; }
    public DateTimeOffset? LastSuccessfulLoginAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public Customer? Customer { get; set; }
}
