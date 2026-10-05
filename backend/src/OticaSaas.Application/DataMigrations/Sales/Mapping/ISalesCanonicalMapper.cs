using System;
using OticaSaas.Application.DataMigrations.Sales.Canonical;

namespace OticaSaas.Application.DataMigrations.Sales.Mapping;

public interface ISalesCanonicalMapper
{
    CanonicalSaleAggregate MapToCanonical(RawSaleDataset raw, string tenantId, string branchId);
}
