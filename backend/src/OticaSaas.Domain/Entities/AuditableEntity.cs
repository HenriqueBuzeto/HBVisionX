namespace OticaSaas.Domain.Entities;

public abstract class AuditableEntity : TenantEntity
{
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public bool IsDeleted { get => DeletedAt.HasValue; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public Guid? DeletedBy { get => DeletedAt.HasValue ? UpdatedBy : null; }
}
