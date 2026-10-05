using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class SecuritySettings
{
    [Key]
    public Guid Id { get; set; }

    public Guid? TenantId { get; set; } // null = Global settings

    public int MaxFailedLoginAttempts { get; set; } = 5;
    public int LockoutDurationMinutes { get; set; } = 15;
    public int MaxRequestsPerMinute { get; set; } = 60;

    public bool EnableDeviceFingerprinting { get; set; } = true;
    public bool EnableSessionAnomalyDetection { get; set; } = true;
    public bool EnableIpReputation { get; set; } = true;
    public bool EnableGeoDetection { get; set; } = true;

    // Navigation
    public Tenant? Tenant { get; set; }
}
