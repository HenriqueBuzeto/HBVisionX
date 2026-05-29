using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CustomerConsent
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid CustomerId { get; set; }

    // Consent flags
    public bool AcceptsWhatsapp { get; set; } = false;
    public bool AcceptsEmail { get; set; } = false;
    public bool AcceptsSms { get; set; } = false;
    public bool AcceptsMarketing { get; set; } = false;
    public bool AcceptsPostSaleTransactional { get; set; } = false;
    public bool OptOutGeneral { get; set; } = false;

    // Consent metadata
    public string ConsentSource { get; set; } = string.Empty; // "form", "website", "pos", "phone", etc.
    public DateTimeOffset ConsentDate { get; set; }
    public string? ConsentIpAddress { get; set; }
    public string? ConsentUserAgent { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    // Navigation
    public Tenant? Tenant { get; set; }
    public Customer? Customer { get; set; }
}
