namespace OticaSaas.Domain.Common;

public interface ICurrentTenantContext
{
    Guid? TenantId { get; }
    bool IsAuthenticated { get; }
}
