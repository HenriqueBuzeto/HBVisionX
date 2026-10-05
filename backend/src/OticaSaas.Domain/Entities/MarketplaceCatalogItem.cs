using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class MarketplaceCatalogItem
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    [Required]
    [MaxLength(50)]
    public string FeatureKey { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
