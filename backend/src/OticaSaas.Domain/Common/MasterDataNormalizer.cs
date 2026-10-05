using System.Text.RegularExpressions;

namespace OticaSaas.Domain.Common;

/// <summary>
/// Utilitário canônico de normalização de strings para Master Data do Catálogo de Produtos.
/// Aplica a mesma regra de normalização do PostgreSQL: UPPER(REGEXP_REPLACE(TRIM(input), '\s+', ' ', 'g'))
/// </summary>
public static class MasterDataNormalizer
{
    private static readonly Regex MultipleSpacesRegex = new(@"\s+", RegexOptions.Compiled);

    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var trimmed = input.Trim();
        var singleSpaced = MultipleSpacesRegex.Replace(trimmed, " ");
        return singleSpaced.ToUpperInvariant();
    }
}
