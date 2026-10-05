using System;
using System.Collections.Generic;
using System.Linq;

namespace OticaSaas.Application.DataMigrations.Sales.Discovery;

public interface ISalesDomainGraphFilter
{
    List<string> FilterSalesTables(IEnumerable<string> tableNames);
}

public sealed class SalesDomainGraphFilter : ISalesDomainGraphFilter
{
    private static readonly string[] SalesKeywords = new[]
    {
        "venda", "pedido", "cupom", "item", "pagto", "pagamento",
        "receber", "caixa", "comissao", "devolucao", "estorno", "os", "prescricao"
    };

    public List<string> FilterSalesTables(IEnumerable<string> tableNames)
    {
        return tableNames
            .Where(name => SalesKeywords.Any(kw => name.Contains(kw, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }
}
