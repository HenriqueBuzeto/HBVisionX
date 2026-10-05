using System;
using OticaSaas.Application.DataMigrations.Sales.Canonical;

namespace OticaSaas.Application.DataMigrations.Sales.Hash;

public interface ISalesBusinessHashCalculator
{
    string CalculateBusinessHash(CanonicalSaleAggregate aggregate);
}
