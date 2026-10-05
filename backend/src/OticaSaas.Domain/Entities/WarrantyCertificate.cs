using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class WarrantyCertificate
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid SaleId { get; set; }
    public Guid ProductId { get; set; }

    public DateOnly WarrantyStartDate { get; set; }
    public DateOnly WarrantyEndDate { get; set; }
    public string Terms { get; set; } = string.Empty;
    public string Status { get; set; } = "active"; // active, expired, claimed

    public DateTimeOffset? WarrantyClaimedAt { get; set; }
    public string? WarrantyClaimReason { get; set; }
    public string? ClaimStatus { get; set; } // e.g. pending, approved, rejected

    // Navigation
    public Tenant? Tenant { get; set; }
    public Customer? Customer { get; set; }
    public Sale? Sale { get; set; }
    public Product? Product { get; set; }
}
