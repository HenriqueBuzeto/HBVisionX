using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class SubscriptionPlan
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal MonthlyPrice { get; set; }
    public decimal YearlyPrice { get; set; }

    public int UserLimit { get; set; }
    public int BranchLimit { get; set; }
    public int StorageLimitGb { get; set; }

    public bool IsActive { get; set; } = true;

    public bool SupportsAiAgents { get; set; }
    public bool SupportsWhatsapp { get; set; }
    public bool SupportsFiscal { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
