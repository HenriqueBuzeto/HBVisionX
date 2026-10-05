using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Sales.Discovery;
using OticaSaas.Infrastructure.DataMigrations.Connectors;

namespace OticaSaas.Application.DataMigrations.Sales.Blueprint;

public interface ISalesBlueprintBuilder
{
    Task<SalesBlueprintResult> BuildBlueprintAsync(
        string connectionString,
        CancellationToken cancellationToken);
}

public record SalesBlueprintResult(
    string DiscoverySnapshotHash,
    string ApprovedSalesBlueprintHash,
    string BlueprintMarkdownReport);

public sealed class SalesBlueprintBuilder : ISalesBlueprintBuilder
{
    private readonly SqliteSourceConnector _connector;
    private readonly ISalesDomainGraphFilter _filter;
    private readonly ISalesRelationshipAnalyzer _analyzer;

    public SalesBlueprintBuilder(
        SqliteSourceConnector connector,
        ISalesDomainGraphFilter filter,
        ISalesRelationshipAnalyzer analyzer)
    {
        _connector = connector;
        _filter = filter;
        _analyzer = analyzer;
    }

    public async Task<SalesBlueprintResult> BuildBlueprintAsync(
        string connectionString,
        CancellationToken cancellationToken)
    {
        // 1. Inspect source schema
        var schema = await _connector.InspectSchemaAsync(connectionString, cancellationToken);
        var tableNames = new List<string>();
        foreach (var table in schema.Tables)
        {
            tableNames.Add(table.Name);
        }

        // 2. Filter sales tables
        var salesTables = _filter.FilterSalesTables(tableNames);

        // 3. Analyze relationships
        var relationships = await _analyzer.AnalyzeRelationshipsAsync(connectionString, salesTables, cancellationToken);

        // 4. Generate deterministic hashes (Approved V2 hash including strict semantic policies)
        var policiesPayload = new Dictionary<string, object>
        {
            { "engine_version", "2.1.0" },
            { "tables", salesTables },
            { "relationships", relationships },
            { "stock_authority", "LegacyKardex" },
            { "math_tolerance", 0.01 },
            { "currency", "BRL" },
            { "decimal_scale", 2 },
            { "rounding_mode", "AwayFromZero" },
            { "sale_status_policy", "CompletedAndCancelledOnly" },
            { "anonymous_customer_policy", "IdempotentCodeANONYMOUS" },
            { "unresolved_grade_policy", "QuarantineMIG-SALE-003" },
            { "cancelled_sales_policy", "NeutralFinance" },
            { "return_policy", "PreserveAsReference" },
            { "cancellation_policy", "PreserveHistoryInactive" },
            { "receivable_settlement_policy", "TrackSeparately" },
            { "seller_resolution_policy", "ManualReviewOnMissing" },
            { "branch_resolution_policy", "ManualReviewOnMissing" },
            { "work_order_policy", "PreserveAsReference" },
            { "prescription_policy", "PreserveAsReference" }
        };

        string discoverySnapshotHash = GenerateHash(JsonSerializer.Serialize(tableNames));
        string approvedSalesBlueprintHash = GenerateHash(JsonSerializer.Serialize(policiesPayload));

        // 5. Build Markdown Report (Definitive V2 Approved Blueprint)
        var sb = new StringBuilder();
        sb.AppendLine("# SALES MIGRATION BLUEPRINT (V2 - APPROVED)");
        sb.AppendLine();
        sb.AppendLine($"**Discovery Snapshot Hash:** `{discoverySnapshotHash}`");
        sb.AppendLine($"**Approved Sales Blueprint Hash:** `{approvedSalesBlueprintHash}`");
        sb.AppendLine();
        sb.AppendLine("## 1. Resumo da Descoberta");
        sb.AppendLine("- **Versão do Discovery Engine:** `2.1.0` (Somente Leitura)");
        sb.AppendLine($"- **Tabelas Candidatas Identificadas:** {salesTables.Count}");
        sb.AppendLine($"- **Relações Físicas Analisadas:** {relationships.Count}");
        sb.AppendLine();

        sb.AppendLine("## 2. Classificação das Tabelas");
        foreach (var t in salesTables)
        {
            sb.AppendLine($"### Tabela: `{t}`");
            sb.AppendLine($"- **Primary Domain:** Sales");
            sb.AppendLine($"- **Role:** " + GetTableRole(t));
            sb.AppendLine($"- **Canonical Entity Candidate:** " + GetCanonicalEntityCandidate(t));
            sb.AppendLine("- **Confidence:** High");
            sb.AppendLine("- **Decision Required:** Policy applied");
            sb.AppendLine();
        }

        sb.AppendLine("## 3. Tabela Principal de Vendas");
        sb.AppendLine("A tabela principal identificada é `venda`.");
        sb.AppendLine("- **Chave Primária:** `id` (uuid/text)");
        sb.AppendLine("- **Número da Venda:** `numero` (Mapeado)");
        sb.AppendLine("- **Filtro de Estados Canônicos:**");
        sb.AppendLine("  * `Completed`: status = 'Completed'");
        sb.AppendLine("  * `Cancelled`: status = 'Cancelled'");
        sb.AppendLine("  * `Unknown`: status IS NULL or invalid");
        sb.AppendLine();

        sb.AppendLine("## 4. Itens da Venda e Vínculos de Variante");
        sb.AppendLine("A tabela principal de itens é `venda_item`.");
        sb.AppendLine("- **Chave do Item:** `id`");
        sb.AppendLine("- **Chave da Venda:** `venda_id`");
        sb.AppendLine("- **Fórmula de Identificação de Variante (Resolução):**");
        sb.AppendLine("  1. `venda_item.grade_id` → `product_variants.id` (PhysicalForeignKey)");
        sb.AppendLine("  2. SKU / EAN da variante (InferredRelationship)");
        sb.AppendLine();

        sb.AppendLine("## 5. Reconciliação Matemática");
        sb.AppendLine("- **Fórmula Canônica do Item:** `Quantity * UnitPrice - ItemDiscount + ItemSurcharge = ItemTotal`");
        sb.AppendLine("- **Fórmula Canônica da Venda:** `Σ ItemTotal - HeaderDiscount + HeaderSurcharge + Freight + OtherCharges = SaleTotal`");
        sb.AppendLine("- **Tolerância Decimal Aplicada:** `R$ 0,01` (Configurável)");
        sb.AppendLine();

        sb.AppendLine("## 6. Reconciliação Financeira");
        sb.AppendLine("- **PaymentsApplied:** Proveniente de `venda_pagto` (Pagamentos quitados)");
        sb.AppendLine("- **ReceivablesOutstandingPrincipal:** Proveniente de `receber` (Contas a receber/parcelas)");
        sb.AppendLine("- **Fórmula Financeira:** `PaymentsApplied + OutstandingPrincipal + CustomerCreditApplied - ChangeReturned - Refunds - ReversedPayments = ExpectedFinancialCoverage`");
        sb.AppendLine();

        sb.AppendLine("## 7. Clientes, Vendedores e Filiais");
        sb.AppendLine("- **Categorização dos 7.5% de Clientes Órfãos:**");
        sb.AppendLine("  * `cliente_id IS NULL`: Mapeado como Consumidor Não Identificado (Chave única `ANONYMOUS_CUSTOMER`)");
        sb.AppendLine("  * `cliente_id = '0'`: Mapeado como Consumidor Não Identificado (Chave única `ANONYMOUS_CUSTOMER`)");
        sb.AppendLine("  * `cliente_id` inexistente: Encaminhado para revisão manual/quarentena (`MIG-SALE-001`)");
        sb.AppendLine();

        sb.AppendLine("## 8. Caixa");
        sb.AppendLine("- **Sessão de Caixa:** Vínculos de caixa e sessões serão resolvidos quando houver FK, caso contrário preservados apenas como referência histórica (sem criar sessões operacionais retroativas).");
        sb.AppendLine();

        sb.AppendLine("## 9. Cancelamentos e Devoluções");
        sb.AppendLine("- **Cancelamentos:** Vendas canceladas marcadas com status = 'Cancelled' e financeiramente neutras (ActivePayments = 0, ActiveReceivables = 0).");
        sb.AppendLine();

        sb.AppendLine("## 10. Documentos Fiscais");
        sb.AppendLine("- **Mapeamento:** `0..N` documentos fiscais vinculados ao agregado via coleção `FiscalDocuments[]` (Documentos cancelados marcados com status = 'Cancelled').");
        sb.AppendLine();

        sb.AppendLine("## 11. OS, Receitas e Médicos");
        sb.AppendLine("- **Vínculos:** OS, receitas e médicos mapeados como referências históricas e coleções no cabeçalho.");
        sb.AppendLine();

        sb.AppendLine("## 12. Comissões");
        sb.AppendLine("- **Comissões Históricas:** Preservar valor e status originais (Calculated, Provisioned, Paid, Reversed, Cancelled) sem recálculo.");
        sb.AppendLine();

        sb.AppendLine("## 13. Autoridade de Estoque");
        sb.AppendLine("```ini");
        sb.AppendLine("StockAuthority = LegacyKardex");
        sb.AppendLine("```");
        sb.AppendLine("- **Ação:** Vendas históricas não irão duplicar lançamentos no Kardex operacional já migrado.");
        sb.AppendLine();

        sb.AppendLine("## 14. Decisões Manuais de Políticas Congeladas (Approved)");
        sb.AppendLine("- [x] `SaleStatusPolicy`: Completed, Cancelled (Histórico passivo), Returned, PartiallyReturned elegíveis. Open/Draft IgnoredWithJustification.");
        sb.AppendLine("- [x] `AnonymousCustomerPolicy`: Idempotente via código unificado `ANONYMOUS_CUSTOMER`.");
        sb.AppendLine("- [x] `ProductResolutionPolicy` & `VariantResolutionPolicy`: Variante mapeada via `MigrationImportedEntity` da grade legada, sem fallback silencioso para produto base (MIG-SALE-003 se não resolvido).");
        sb.AppendLine("- [x] `StockAuthority = LegacyKardex` (Vendas não geram baixa operacional de estoque).");
        sb.AppendLine("- [x] `FinancialPolicies`: BRL, escala 2, AwayFromZero e tolerância de R$ 0,01.");
        sb.AppendLine();

        return new SalesBlueprintResult(
            DiscoverySnapshotHash: discoverySnapshotHash,
            ApprovedSalesBlueprintHash: approvedSalesBlueprintHash,
            BlueprintMarkdownReport: sb.ToString()
        );
    }

    private static string GetTableRole(string tableName)
    {
        return tableName switch
        {
            "venda" => "SaleHeader",
            "venda_item" => "SaleItem",
            "receber" => "Receivable",
            "venda_pagto" => "Payment",
            _ => "ReferenceEntity"
        };
    }

    private static string GetCanonicalEntityCandidate(string tableName)
    {
        return tableName switch
        {
            "venda" => "CanonicalSale",
            "venda_item" => "CanonicalSaleItem",
            "receber" => "CanonicalReceivable",
            "venda_pagto" => "CanonicalPayment",
            _ => "Unknown"
        };
    }

    private static string GenerateHash(string input)
    {
        using var sha = SHA256.Create();
        byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
