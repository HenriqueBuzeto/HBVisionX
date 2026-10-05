using System;

namespace OticaSaas.Application.DataMigrations.Sales.Mapping;

public interface ISalesPromotionPlanHasher
{
    string GeneratePromotionPlanHash(string approvedBlueprintHash);
}
