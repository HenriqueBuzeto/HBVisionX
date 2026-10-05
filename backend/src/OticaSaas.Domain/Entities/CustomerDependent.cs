using System;
using System.ComponentModel.DataAnnotations;

namespace OticaSaas.Domain.Entities;

public sealed class CustomerDependent
{
    [Key]
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }
    public Guid ResponsibleCustomerId { get; set; }
    public Guid DependentCustomerId { get; set; }
    public string Relationship { get; set; } = string.Empty; // e.g. son, spouse, other

    // Navigation
    public Tenant? Tenant { get; set; }
    public Customer? ResponsibleCustomer { get; set; }
    public Customer? DependentCustomer { get; set; }
}
