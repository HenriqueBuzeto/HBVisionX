using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Application.DataMigrations.Discovery.Abstractions;

namespace OticaSaas.Application.DataMigrations.Discovery.Services;

public sealed class DomainClassificationService : IDomainClassificationService
{
    public Task<List<TableClassification>> ClassifyTablesAsync(
        SchemaKnowledgeGraph graph,
        CancellationToken cancellationToken)
    {
        var classifications = new List<TableClassification>();

        foreach (var node in graph.Nodes)
        {
            var tNameLower = node.TableName.ToLowerInvariant();
            string suggestedDomain = "Unknown";
            string suggestedEntity = "Unknown";
            string suggestedRole = "ReferenceEntity";
            decimal confidence = 0.5m;
            var evidences = new List<string>();

            var cols = node.Columns.Select(c => c.ColumnName.ToLowerInvariant()).ToList();
            var profiles = node.ColumnProfiles;

            // 1. CUSTOMERS DOMAIN DETECTION
            if (cols.Contains("cpf") || cols.Contains("cnpj") || tNameLower.Contains("cliente") || tNameLower.Contains("customer"))
            {
                suggestedDomain = "Customers";
                suggestedEntity = "CanonicalCustomer";
                suggestedRole = "MasterEntity";
                confidence = 0.85m;
                evidences.Add("Contains document identifier fields (CPF/CNPJ)");
                if (tNameLower.Contains("cliente"))
                {
                    confidence += 0.1m;
                    evidences.Add("Table name matches customer semantics");
                }
            }
            // 2. PRODUCTS DOMAIN DETECTION
            else if (cols.Contains("sku") || cols.Contains("codigo_barras") || cols.Contains("ean") || 
                     tNameLower.Contains("produto") || tNameLower.Contains("product") || tNameLower.Contains("marca") || 
                     tNameLower.Contains("categoria") || tNameLower.Contains("grupo"))
            {
                suggestedDomain = "Products";
                
                if (tNameLower.Contains("audit") || cols.Contains("acao_audit") || cols.Contains("data_audit"))
                {
                    suggestedEntity = "None";
                    suggestedRole = "AuditHistoryCandidate";
                    confidence = 0.90m;
                    evidences.Add("Table name ends with _audit or contains audit logs");
                }
                else if (tNameLower.Equals("public.produto_grade") || tNameLower.EndsWith("produto_grade"))
                {
                    suggestedEntity = "CanonicalProductVariant";
                    suggestedRole = "VariantEntity";
                    confidence = 0.95m;
                    evidences.Add("Contains variant specifications (color, size, stock) for products");
                }
                else if (tNameLower.Equals("public.produto_lote") || tNameLower.EndsWith("produto_lote"))
                {
                    suggestedEntity = "CanonicalProductLot";
                    suggestedRole = "LotEntity";
                    confidence = 0.95m;
                    evidences.Add("Contains tracking lot details for products");
                }
                else if (tNameLower.Contains("mov") || tNameLower.Contains("kardex") || cols.Contains("qtd_antiga") || cols.Contains("qtd_nova"))
                {
                    suggestedEntity = "CanonicalInventoryMovement";
                    suggestedRole = "Transaction";
                    confidence = 0.95m;
                    evidences.Add("Contains product movement history (old/new qty, type, reason)");
                }
                else if (tNameLower.Contains("estoque") || tNameLower.Contains("saldo") || tNameLower.Contains("balance"))
                {
                    suggestedEntity = "CanonicalStockBalance";
                    suggestedRole = "Balance";
                    confidence = 0.90m;
                    evidences.Add("Product stock balance table semantics");
                }
                else if (tNameLower.Contains("marca"))
                {
                    suggestedEntity = "CanonicalProductReference.Brand";
                    suggestedRole = "ReferenceEntity";
                    confidence = 0.95m;
                    evidences.Add("Table matches Brand domain metadata");
                }
                else if (tNameLower.Contains("categoria") || tNameLower.Contains("grupo"))
                {
                    suggestedEntity = "CanonicalProductReference.Category";
                    suggestedRole = "ReferenceEntity";
                    confidence = 0.92m;
                    evidences.Add("Table matches Category/Group metadata");
                }
                else if (tNameLower.Contains("colecao") || tNameLower.Contains("colecoes"))
                {
                    suggestedEntity = "CanonicalProductReference.Collection";
                    suggestedRole = "ReferenceEntity";
                    confidence = 0.92m;
                    evidences.Add("Table matches Collection metadata");
                }
                else
                {
                    suggestedEntity = "CanonicalProduct";
                    suggestedRole = "MasterEntity";
                    confidence = 0.88m;
                    evidences.Add("Contains key product identifier properties (SKU, name, barcode)");
                }
            }
            // 3. SALES DOMAIN DETECTION
            else if (tNameLower.Contains("venda") || tNameLower.Contains("sale") || tNameLower.Contains("pedido") || tNameLower.Contains("orcamento"))
            {
                suggestedDomain = "Sales";
                confidence = 0.85m;
                evidences.Add("Table name matches sales transactional semantics");

                if (tNameLower.Contains("item") || tNameLower.Contains("itens") || cols.Contains("codproduto"))
                {
                    suggestedEntity = "CanonicalSaleItem";
                    suggestedRole = "AssociativeTable";
                    evidences.Add("Contains items reference linked to products");
                }
                else
                {
                    suggestedEntity = "CanonicalSale";
                    suggestedRole = "Transaction";
                    evidences.Add("Master sale transaction table");
                }
            }
            // 4. FINANCE DOMAIN DETECTION
            else if (tNameLower.Contains("pagar") || tNameLower.Contains("receber") || tNameLower.Contains("parcela") || 
                     tNameLower.Contains("duplicata") || tNameLower.Contains("caixa") || tNameLower.Contains("financeiro"))
            {
                suggestedDomain = "Finance";
                suggestedRole = "Transaction";
                confidence = 0.88m;
                evidences.Add("Table matches financial registry semantics");

                if (tNameLower.Contains("receber") || tNameLower.Contains("recebivel"))
                {
                    suggestedEntity = "CanonicalReceivable";
                }
                else if (tNameLower.Contains("pagar"))
                {
                    suggestedEntity = "CanonicalPayable";
                }
                else
                {
                    suggestedEntity = "CanonicalCashRegister";
                }
            }
            else
            {
                evidences.Add("Generic database table without obvious target domain keywords");
            }

            // Associative table detection by relationship analysis
            var outgoingEdges = graph.Edges.Where(e => e.SourceTable.Equals(node.TableName, StringComparison.OrdinalIgnoreCase)).ToList();
            if (outgoingEdges.Count >= 2 && suggestedRole != "MasterEntity")
            {
                // References multiple other tables -> likely associative
                suggestedRole = "AssociativeTable";
                confidence = Math.Max(confidence, 0.80m);
                evidences.Add($"Outgoing relations to {outgoingEdges.Count} different tables (associative pattern)");
            }

            classifications.Add(new TableClassification(
                TableName: node.TableName,
                SuggestedDomain: suggestedDomain,
                SuggestedEntity: suggestedEntity,
                SuggestedRole: suggestedRole,
                Confidence: confidence,
                Evidences: evidences,
                ApprovalStatus: "Pending"
            ));
        }

        return Task.FromResult(classifications);
    }
}
