using OticaSaas.Domain.Entities;

namespace OticaSaas.Application.Services.Purchases;

public interface IPurchaseOrderSnapshotHasher
{
    string GenerateSnapshotHash(PurchaseOrder order);
}
