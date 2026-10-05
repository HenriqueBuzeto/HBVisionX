using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class Laboratory : AuditableEntity
{
    public Guid BranchId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Contact { get; set; }
    public string? Address { get; set; }
    public string[]? Tags { get; set; }
    public string? Notes { get; set; }

    public string? Document { get; set; }

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool Active { get => !DeletedAt.HasValue; }
    
    public string? ContactName { get; set; }
    public int DefaultDeadlineDays { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Whatsapp { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
}
