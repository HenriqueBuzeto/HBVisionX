namespace OticaSaas.Domain.Common;

public interface ITenantScopedEntity
{
    Guid TenantId { get; }
}
