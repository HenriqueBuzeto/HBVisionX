using System;
using System.Collections.Generic;
using System.Linq;

namespace OticaSaas.Domain.Services;

public sealed record StorePlanItem(Guid BranchId, string PlanCode, decimal BasePrice);

public sealed record CalculatedStoreDiscount(
    Guid BranchId,
    string PlanCode,
    decimal BasePrice,
    int StorePosition,
    decimal DiscountPercentage,
    decimal FinalPrice);

/// <summary>
/// Motor determinístico de cálculo de desconto progressivo para redes de lojas.
/// Regras aprovadas:
/// - Loja 1: Preço cheio (prioridade para a loja PRO quando houver plano misto).
/// - Lojas 2–3: 10% de desconto.
/// - Lojas 4–5: 15% de desconto.
/// - Lojas 6+: 20% de desconto.
/// </summary>
public static class NetworkProgressiveDiscountEngine
{
    public static List<CalculatedStoreDiscount> Calculate(IEnumerable<StorePlanItem> stores)
    {
        if (stores == null) return [];

        // Ordenação determinística:
        // 1. Pro primeiro (para garantir que a loja integral seja Pro se houver mista)
        // 2. Maior preço base decrescente
        // 3. BranchId como desempate estável
        var orderedStores = stores
            .OrderByDescending(s => s.PlanCode.Equals(CommercialPlanCatalog.PlanPro, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            .ThenByDescending(s => s.BasePrice)
            .ThenBy(s => s.BranchId)
            .ToList();

        var result = new List<CalculatedStoreDiscount>(orderedStores.Count);

        for (int i = 0; i < orderedStores.Count; i++)
        {
            var store = orderedStores[i];
            int position = i + 1; // 1-indexed

            decimal discountPercentage = position switch
            {
                1 => 0m,          // 1ª loja: integral (0%)
                2 or 3 => 10.00m, // 2ª e 3ª lojas: 10%
                4 or 5 => 15.00m, // 4ª e 5ª lojas: 15%
                _ => 20.00m       // 6ª loja em diante: 20%
            };

            // Cálculo monetário com arredondamento bancário decimal a 2 casas
            decimal discountMultiplier = (100.00m - discountPercentage) / 100.00m;
            decimal finalPrice = Math.Round(store.BasePrice * discountMultiplier, 2, MidpointRounding.AwayFromZero);

            result.Add(new CalculatedStoreDiscount(
                BranchId: store.BranchId,
                PlanCode: store.PlanCode,
                BasePrice: store.BasePrice,
                StorePosition: position,
                DiscountPercentage: discountPercentage,
                FinalPrice: finalPrice
            ));
        }

        return result;
    }
}
