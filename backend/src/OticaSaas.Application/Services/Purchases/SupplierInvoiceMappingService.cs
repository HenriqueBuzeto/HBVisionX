using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases
{
    public sealed class SupplierInvoiceMappingService : ISupplierInvoiceMappingService
    {
        private readonly AppDbContext _db;
        private readonly ISupplierInvoiceAuditService _auditService;

        public SupplierInvoiceMappingService(AppDbContext db, ISupplierInvoiceAuditService auditService)
        {
            _db = db;
            _auditService = auditService;
        }

        public async Task MapInvoiceItemsAsync(Guid tenantId, Guid invoiceId, CancellationToken cancellationToken)
        {
            var invoice = await _db.SupplierInvoices
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == invoiceId, cancellationToken);

            if (invoice == null)
            {
                throw new ArgumentException($"Supplier invoice {invoiceId} not found.");
            }

            // Load active products and barcodes for mapping
            var activeProducts = await _db.Products
                .Where(p => p.TenantId == tenantId && p.Status == "active")
                .ToListAsync(cancellationToken);

            var barcodes = await _db.ProductBarcodes
                .Where(b => b.TenantId == tenantId)
                .ToListAsync(cancellationToken);

            foreach (var item in invoice.Items)
            {
                // 1. Check for previously approved and active mappings
                if (invoice.SupplierId.HasValue)
                {
                    var approvedMapping = await _db.SupplierInvoiceProductMappings
                        .FirstOrDefaultAsync(m => m.TenantId == tenantId 
                            && m.SupplierId == invoice.SupplierId.Value 
                            && m.SupplierProductCode == item.SupplierProductCode 
                            && m.Status == "APPROVED" 
                            && m.InvalidatedAt == null, cancellationToken);

                    if (approvedMapping != null)
                    {
                        item.ProductId = approvedMapping.ProductId;
                        item.ProductVariantId = approvedMapping.ProductVariantId;
                        item.MappingStatus = "MAPPED";
                        item.ConversionFactorSnapshot = approvedMapping.ConversionFactor;
                        item.StockUnit = approvedMapping.CommercialUnit;
                        item.CalculatedStockQuantity = item.CommercialQuantity * approvedMapping.ConversionFactor;
                        item.MappingSourceSnapshot = "APPROVED_MAPPING";
                        item.MappingConfidenceSnapshot = 1.0m;
                        item.MappingApprovedBySnapshot = approvedMapping.ApprovedBy;
                        item.MappingApprovedAtSnapshot = approvedMapping.ApprovedAt;
                        continue;
                    }
                }

                // 2. GTIN matching
                if (!string.IsNullOrEmpty(item.Gtin) || !string.IsNullOrEmpty(item.TaxableGtin))
                {
                    var queryGtin = !string.IsNullOrEmpty(item.Gtin) ? item.Gtin : item.TaxableGtin;
                    var matchedBarcodes = barcodes.Where(b => b.Barcode == queryGtin).ToList();

                    if (matchedBarcodes.Count == 1)
                    {
                        var match = matchedBarcodes.First();
                        item.ProductId = match.ProductId;
                        item.ProductVariantId = match.ProductVariantId;
                        item.MappingStatus = "SUGGESTED"; // GTIN resolved automatically is a suggestion until approved
                        item.MappingSourceSnapshot = "GTIN_MATCH";
                        item.MappingConfidenceSnapshot = 0.95m;
                        continue;
                    }
                    else if (matchedBarcodes.Count > 1)
                    {
                        item.MappingStatus = "AMBIGUOUS";
                        item.MappingSourceSnapshot = "GTIN_DUPLICATE";
                        item.MappingConfidenceSnapshot = 0.50m;
                        continue;
                    }
                }

                // 3. SupplierProductCode as SKU matching
                if (!string.IsNullOrEmpty(item.SupplierProductCode))
                {
                    var matchedProducts = activeProducts.Where(p => p.Sku == item.SupplierProductCode).ToList();
                    if (matchedProducts.Count == 1)
                    {
                        item.ProductId = matchedProducts.First().Id;
                        item.MappingStatus = "SUGGESTED";
                        item.MappingSourceSnapshot = "SKU_MATCH";
                        item.MappingConfidenceSnapshot = 0.90m;
                        continue;
                    }
                }

                // 4. Description similarity matching
                double bestScore = 0;
                Product? bestProduct = null;

                foreach (var product in activeProducts)
                {
                    double score = CalculateSimilarity(item.Description, product.Name);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestProduct = product;
                    }
                }

                if (bestScore >= 0.70 && bestProduct != null)
                {
                    item.ProductId = bestProduct.Id;
                    item.MappingStatus = "SUGGESTED";
                    item.MappingSourceSnapshot = "DESCRIPTION_SIMILARITY";
                    item.MappingConfidenceSnapshot = (decimal)bestScore;
                }
                else
                {
                    item.MappingStatus = "UNMAPPED";
                    item.MappingConfidenceSnapshot = 0.0m;
                }
            }

            await _db.SaveChangesAsync(cancellationToken);

            // Update Invoice Status if supplier candidate resolved
            if (invoice.Status != "SUPPLIER_REVIEW_REQUIRED")
            {
                string previousStatus = invoice.Status;
                string newStatus = invoice.Items.All(i => i.MappingStatus == "MAPPED") ? "READY" : "PENDING_MAPPING";

                if (previousStatus != newStatus)
                {
                    invoice.Status = newStatus;
                    await _db.SaveChangesAsync(cancellationToken);

                    await _auditService.LogStatusTransitionAsync(
                        tenantId,
                        invoice.Id,
                        previousStatus,
                        newStatus,
                        Guid.Empty,
                        "Mapeamento automático de produtos executado.",
                        cancellationToken);
                }
            }
        }

        public async Task ApproveMappingAsync(
            Guid tenantId,
            Guid itemId,
            Guid productId,
            Guid? productVariantId,
            decimal conversionFactor,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var item = await _db.SupplierInvoiceItems
                .Include(i => i.SupplierInvoice)
                .FirstOrDefaultAsync(i => i.SupplierInvoice!.TenantId == tenantId && i.Id == itemId, cancellationToken);

            if (item == null)
            {
                throw new ArgumentException($"Invoice item {itemId} not found.");
            }

            var invoice = item.SupplierInvoice;
            if (invoice == null || !invoice.SupplierId.HasValue)
            {
                throw new InvalidOperationException("Cannot map items for invoices without an approved supplier.");
            }

            // Update item to MAPPED
            item.ProductId = productId;
            item.ProductVariantId = productVariantId;
            item.MappingStatus = "MAPPED";
            item.ConversionFactorSnapshot = conversionFactor;
            item.CalculatedStockQuantity = item.CommercialQuantity * conversionFactor;
            item.MappingSourceSnapshot = "MANUAL_APPROVAL";
            item.MappingConfidenceSnapshot = 1.0m;
            item.MappingApprovedBySnapshot = userId;
            item.MappingApprovedAtSnapshot = DateTimeOffset.UtcNow;

            // Upsert the SupplierInvoiceProductMapping reusable setting
            var existingMapping = await _db.SupplierInvoiceProductMappings
                .FirstOrDefaultAsync(m => m.TenantId == tenantId 
                    && m.SupplierId == invoice.SupplierId.Value 
                    && m.SupplierProductCode == item.SupplierProductCode, cancellationToken);

            if (existingMapping != null)
            {
                existingMapping.ProductId = productId;
                existingMapping.ProductVariantId = productVariantId;
                existingMapping.CommercialUnit = item.CommercialUnit;
                existingMapping.ConversionFactor = conversionFactor;
                existingMapping.Status = "APPROVED";
                existingMapping.Confidence = 1.0m;
                existingMapping.ApprovedBy = userId;
                existingMapping.ApprovedAt = DateTimeOffset.UtcNow;
                existingMapping.ValidFrom = DateTimeOffset.UtcNow;
                existingMapping.InvalidatedAt = null;
                existingMapping.InvalidatedBy = null;
                existingMapping.InvalidationReason = null;
                existingMapping.Version++;
            }
            else
            {
                var newMapping = new SupplierInvoiceProductMapping
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    SupplierId = invoice.SupplierId.Value,
                    SupplierProductCode = item.SupplierProductCode,
                    CommercialUnit = item.CommercialUnit,
                    ProductId = productId,
                    ProductVariantId = productVariantId,
                    ConversionFactor = conversionFactor,
                    Status = "APPROVED",
                    MappingSource = "MANUAL_APPROVAL",
                    Confidence = 1.0m,
                    ApprovedBy = userId,
                    ApprovedAt = DateTimeOffset.UtcNow,
                    ValidFrom = DateTimeOffset.UtcNow,
                    Version = 1
                };

                _db.SupplierInvoiceProductMappings.Add(newMapping);
            }

            await _db.SaveChangesAsync(cancellationToken);

            // Re-evaluate invoice status
            await MapInvoiceItemsAsync(tenantId, invoice.Id, cancellationToken);
        }

        public async Task InvalidateMappingAsync(
            Guid tenantId,
            Guid mappingId,
            Guid userId,
            string reason,
            CancellationToken cancellationToken)
        {
            var mapping = await _db.SupplierInvoiceProductMappings
                .FirstOrDefaultAsync(m => m.TenantId == tenantId && m.Id == mappingId, cancellationToken);

            if (mapping == null)
            {
                throw new ArgumentException("Mapping not found.");
            }

            mapping.Status = "INVALIDATED";
            mapping.InvalidatedAt = DateTimeOffset.UtcNow;
            mapping.InvalidatedBy = userId;
            mapping.InvalidationReason = reason;

            await _db.SaveChangesAsync(cancellationToken);
        }

        private static double CalculateSimilarity(string s1, string s2)
        {
            if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2)) return 0;
            s1 = s1.ToLowerInvariant().Trim();
            s2 = s2.ToLowerInvariant().Trim();
            int n = s1.Length;
            int m = s2.Length;
            int[,] d = new int[n + 1, m + 1];

            for (int i = 0; i <= n; d[i, 0] = i++) ;
            for (int j = 0; j <= m; d[0, j] = j++) ;

            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    int cost = (s2[j - 1] == s1[i - 1]) ? 0 : 1;
                    d[i, j] = Math.Min(
                        Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                        d[i - 1, j - 1] + cost);
                }
            }
            int maxLen = Math.Max(n, m);
            return 1.0 - ((double)d[n, m] / maxLen);
        }
    }
}
