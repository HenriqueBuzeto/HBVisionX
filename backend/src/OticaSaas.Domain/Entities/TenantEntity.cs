using OticaSaas.Domain.Common;

namespace OticaSaas.Domain.Entities;

public abstract class TenantEntity : BaseEntity, ITenantScopedEntity
{
    public Guid TenantId { get; set; }
}
