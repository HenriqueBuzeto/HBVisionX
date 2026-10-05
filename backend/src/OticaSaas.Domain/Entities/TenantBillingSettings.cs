using System;

namespace OticaSaas.Domain.Entities;

public sealed class TenantBillingSettings : BaseEntity
{
    public Guid TenantId { get; set; }
    public Tenant? Tenant { get; set; }

    public int GracePeriodDays { get; set; } = 3;
    public bool AutoBlockEnabled { get; set; } = true;
    public bool AutoReactivateEnabled { get; set; } = true;
    public bool SendEmailNotifications { get; set; } = true;
    public bool SendWhatsappNotifications { get; set; } = false;
    public int TrustReleaseMaxDays { get; set; } = 15;
    public int ReadOnlyBeforeBlockDays { get; set; } = 0; // 0 means direct to block
}
