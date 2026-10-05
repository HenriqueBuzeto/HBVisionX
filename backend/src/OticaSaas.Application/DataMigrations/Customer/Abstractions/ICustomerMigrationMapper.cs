using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DataMigrations.Customer.Abstractions;

public interface ICustomerMigrationMapper
{
    OticaSaas.Domain.Entities.Customer Map(
        Func<string, string?> getStringVal,
        Guid tenantId,
        Guid branchId);
}
