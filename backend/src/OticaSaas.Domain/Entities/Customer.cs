namespace OticaSaas.Domain.Entities;

public class Customer : AuditableEntity
{
    public Guid? OriginBranchId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Cpf { get; set; }
    public string? Rg { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Gender { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Whatsapp { get; set; }
    public string? CpfHash { get; set; }
    public string? EmailNormalizedHash { get; set; }
    public string? PhoneNormalizedHash { get; set; }
    public string? Address { get; set; }
    public string[]? Tags { get; set; }
    public string? Notes { get; set; }
    public Guid? InsuranceId { get; set; }
    public string? CustomerType { get; set; }

    public Insurance? Insurance { get; set; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool IsAnonymized { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public DateTimeOffset? AnonymizedAt { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid? AnonymizedBy { get; set; }

    public ICollection<CustomerChangeRequest> ChangeRequests { get; set; } = [];
    public ICollection<CustomerTag> CustomerTags { get; set; } = [];
}
