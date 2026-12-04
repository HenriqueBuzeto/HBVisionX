using System.Collections.Frozen;

namespace OticaSaas.Api.Security;

public sealed record LegacyPermissionAlias(
    string LegacyCode,
    string CanonicalCode,
    string MigrationStatus,
    string Description
);

public static class LegacyPermissionAliases
{
    public static readonly IReadOnlyList<LegacyPermissionAlias> Mappings = new List<LegacyPermissionAlias>
    {
        new("customer.view", "customers.view", "MIGRATED", "Alias no singular para o plural canonico"),
        new("customer.create", "customers.create", "MIGRATED", "Alias no singular para o plural canonico"),
        new("customer.edit", "customers.edit", "MIGRATED", "Alias no singular para o plural canonico"),
        new("customer.delete", "customers.delete", "MIGRATED", "Alias no singular para o plural canonico"),
        new("comercial.orcamentos.criar", "quotes.create", "MIGRATED", "Alias em portugues legado para canonico"),
        new("comercial.orcamentos.visualizar", "quotes.view", "MIGRATED", "Alias em portugues legado para canonico"),
        new("comercial.devolucoes.processar", "returns.process", "MIGRATED", "Alias em portugues legado para canonico"),
        new("estoque.inventario.aprovar", "stock.inventory.approve", "MIGRATED", "Alias em portugues legado para canonico"),
        new("financeiro.dre.visualizar", "finance.dre.view", "MIGRATED", "Alias em portugues legado para canonico"),
        new("financeiro.dre.visualizar_todas_filiais", "finance.dre.view_all_branches", "MIGRATED", "Alias em portugues legado para canonico consolidado"),
        new("financeiro.fluxo.visualizar", "finance.cashflow.view", "MIGRATED", "Alias em portugues legado para canonico")
    };

    private static readonly FrozenDictionary<string, string> AliasMap = Mappings
        .ToFrozenDictionary(m => m.LegacyCode, m => m.CanonicalCode, StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return code;
        return AliasMap.TryGetValue(code.Trim(), out var canonical) ? canonical : code.Trim();
    }
}
