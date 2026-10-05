using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class TenantFeatures
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    // CRM Feature Flags
    public bool CrmAiEnabled { get; set; } = false;
    public bool CrmAutomationEnabled { get; set; } = false;
    public bool CrmWhatsappEnabled { get; set; } = false;
    public bool CrmAgentEnabled { get; set; } = false;

    // Silence Window Configuration
    public string? AllowedStartTime { get; set; } = "09:00"; // HH:mm format
    public string? AllowedEndTime { get; set; } = "18:00"; // HH:mm format
    public bool AllowSunday { get; set; } = false;
    public bool AllowHolidays { get; set; } = false;
    public bool AllowNegativeStock { get; set; } = false;
    public bool AllowDeliveryWithDebt { get; set; } = false;
    public bool RequireManagerApprovalForDiscounts { get; set; } = true;

    public bool HasOpticalProduction { get; set; }
    public bool HasMultiBranchInventory { get; set; }
    public bool HasTelemedicine { get; set; }

    public bool FiscalEnabled { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
}
