using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/stock/import-xml")]
public sealed class StockImportController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditLogService _audit;

    public StockImportController(AppDbContext db, AuditLogService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpPost("preview")]
    public async Task<IActionResult> PreviewImport([FromBody] ImportXmlDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        ParsedNfe nfe;
        try
        {
            nfe = ParseSimulatedXml(dto.XmlContent);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = $"Falha ao ler XML: {ex.Message}" });
        }

        // Validate AccessKey Length
        if (string.IsNullOrEmpty(nfe.AccessKey) || nfe.AccessKey.Length != 44)
        {
            return BadRequest(new { error = "Chave de acesso inválida. Deve conter exatamente 44 dígitos." });
        }

        // Check Duplicity
        var duplicate = await _db.SupplierInvoices
            .AnyAsync(si => si.TenantId == tenantId && si.BranchId == dto.BranchId && si.AccessKey == nfe.AccessKey, cancellationToken);

        if (duplicate)
        {
            await _audit.LogAsync(tenantId, "stock.import.duplicate_blocked", "SupplierInvoice", null, userId, dto.BranchId,
                after: new { nfe.AccessKey, dto.BranchId }, cancellationToken: cancellationToken);
            return StatusCode(409, new { error = "XML/nota já importada para esta filial." });
        }

        var (diagnostics, discrepancies) = await GenerateDiagnosticsAsync(tenantId, dto.BranchId, nfe, dto.PurchaseOrderId, cancellationToken);

        await _audit.LogAsync(tenantId, "stock.import.preview_executed", "SupplierInvoice", null, userId, dto.BranchId,
            after: new { nfe.AccessKey, dto.BranchId, PurchaseOrderId = dto.PurchaseOrderId }, cancellationToken: cancellationToken);

        return Ok(new
        {
            InvoiceHeader = new { nfe.InvoiceNumber, nfe.AccessKey, nfe.IssueDate, nfe.TotalAmount },
            Supplier = new { nfe.SupplierCnpj, nfe.SupplierName, nfe.SupplierIe, nfe.SupplierAddress },
            Diagnostics = diagnostics,
            Discrepancies = discrepancies
        });
    }

    [HttpPost("confirm")]
    public async Task<IActionResult> ConfirmImport([FromBody] ImportXmlDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        ParsedNfe nfe;
        try
        {
            nfe = ParseSimulatedXml(dto.XmlContent);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = $"Falha ao ler XML: {ex.Message}" });
        }

        // Validate AccessKey Length
        if (string.IsNullOrEmpty(nfe.AccessKey) || nfe.AccessKey.Length != 44)
        {
            return BadRequest(new { error = "Chave de acesso inválida. Deve conter exatamente 44 dígitos." });
        }

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        // Check duplicate again inside transaction with locking/safety
        var duplicate = await _db.SupplierInvoices
            .AnyAsync(si => si.TenantId == tenantId && si.BranchId == dto.BranchId && si.AccessKey == nfe.AccessKey, cancellationToken);

        if (duplicate)
        {
            await _audit.LogAsync(tenantId, "stock.import.duplicate_blocked", "SupplierInvoice", null, userId, dto.BranchId,
                after: new { nfe.AccessKey, dto.BranchId }, cancellationToken: cancellationToken);
            return StatusCode(409, new { error = "XML/nota já importada para esta filial." });
        }

        // Resolve Supplier
        var supplier = await _db.Suppliers
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Document == nfe.SupplierCnpj && s.DeletedAt == null, cancellationToken);

        if (supplier == null)
        {
            supplier = new Supplier
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = nfe.SupplierName,
                Document = nfe.SupplierCnpj,
                StateRegistration = nfe.SupplierIe,
                Address = nfe.SupplierAddress,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            _db.Suppliers.Add(supplier);
            await _db.SaveChangesAsync(cancellationToken);
        }

        // Save Supplier Invoice
        var invoice = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = dto.BranchId,
            SupplierId = supplier.Id,
            PurchaseOrderId = dto.PurchaseOrderId,
            InvoiceNumber = nfe.InvoiceNumber,
            AccessKey = nfe.AccessKey,
            IssueDate = nfe.IssueDate,
            TotalAmount = nfe.TotalAmount,
            XmlContent = dto.XmlContent,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };
        _db.SupplierInvoices.Add(invoice);
        await _db.SaveChangesAsync(cancellationToken);

        var (diagnostics, discrepancies) = await GenerateDiagnosticsAsync(tenantId, dto.BranchId, nfe, dto.PurchaseOrderId, cancellationToken);

        // Map XML Items to real products (match or create)
        foreach (var diag in diagnostics)
        {
            Guid productId;
            if (diag.MatchedProductId.HasValue)
            {
                productId = diag.MatchedProductId.Value;
            }
            else
            {
                // Create new product
                var newProduct = new Product
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    Sku = diag.SuggestedSku,
                    Name = diag.Description,
                    ProductType = "accessory", // default type
                    Cost = diag.UnitCost,
                    Price = diag.UnitCost * 1.5m,
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _db.Products.Add(newProduct);

                if (!string.IsNullOrEmpty(diag.Barcode))
                {
                    _db.ProductBarcodes.Add(new ProductBarcode
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        ProductId = newProduct.Id,
                        Barcode = diag.Barcode
                    });
                }
                await _db.SaveChangesAsync(cancellationToken);
                productId = newProduct.Id;
            }

            // Update StockBalance with Concurrency Row Lock SELECT FOR UPDATE
            StockBalance? balance = null;
            if (_db.Database.IsNpgsql())
            {
                balance = await _db.StockBalances
                    .FromSqlRaw("SELECT * FROM stock_balances WHERE branch_id = {0} AND product_id = {1} AND tenant_id = {2} FOR UPDATE", 
                        dto.BranchId, productId, tenantId)
                    .FirstOrDefaultAsync(cancellationToken);
            }
            else
            {
                // Fallback for InMemory test database
                balance = await _db.StockBalances
                    .FirstOrDefaultAsync(sb => sb.BranchId == dto.BranchId && sb.ProductId == productId && sb.TenantId == tenantId, cancellationToken);
            }

            decimal physicalQtyBefore = 0;
            if (balance == null)
            {
                balance = new StockBalance
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = dto.BranchId,
                    ProductId = productId,
                    PhysicalQuantity = diag.Quantity,
                    ReservedQuantity = 0,
                    LegacyInTransferQuantity = 0,
                    LegacyInConditionalQuantity = 0,
                    BlockedQuantity = 0,
                    LegacyConsignedQuantity = 0,
                    Status = "active",
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _db.StockBalances.Add(balance);
            }
            else
            {
                physicalQtyBefore = balance.PhysicalQuantity;
                balance.PhysicalQuantity += diag.Quantity;
                balance.UpdatedAt = DateTimeOffset.UtcNow;
                balance.UpdatedBy = userId;
                _db.StockBalances.Update(balance);
            }
            await _db.SaveChangesAsync(cancellationToken);

            // Write Stock Movement
            var movement = new StockMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = dto.BranchId,
                ProductId = productId,
                PhysicalDelta = diag.Quantity,
                PhysicalBefore = physicalQtyBefore,
                PhysicalAfter = physicalQtyBefore + diag.Quantity,
                MovementType = "purchase_in",
                ReferenceType = "supplier_invoice",
                ReferenceId = invoice.Id,
                UserId = userId,
                Status = "posted",
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            _db.StockMovements.Add(movement);
        }

        // Save Discrepancies
        foreach (var disc in discrepancies)
        {
            var entity = new StockImportDiscrepancy
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = dto.BranchId,
                SupplierInvoiceId = invoice.Id,
                PurchaseOrderItemId = disc.PurchaseOrderItemId,
                ProductId = disc.ProductId,
                Type = disc.Type,
                ExpectedValue = disc.ExpectedValue,
                ReceivedValue = disc.ReceivedValue,
                Description = disc.Description,
                Resolved = false,
                CreatedAt = DateTime.UtcNow
            };
            _db.StockImportDiscrepancies.Add(entity);

            await _audit.LogAsync(tenantId, "stock.import.discrepancy_created", "StockImportDiscrepancy", entity.Id, userId, dto.BranchId,
                after: new { entity.Id, entity.Type, entity.Description }, cancellationToken: cancellationToken);
        }

        // Update Purchase Order Quantities/Status if associated
        if (dto.PurchaseOrderId.HasValue)
        {
            var po = await _db.PurchaseOrders
                .Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.Id == dto.PurchaseOrderId.Value && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

            if (po != null)
            {
                foreach (var item in po.Items)
                {
                    // match item by description similarity or product ID
                    var diagItem = diagnostics.FirstOrDefault(d => 
                        (item.ProductId.HasValue && d.MatchedProductId == item.ProductId) || 
                        d.Description.Equals(item.Description, StringComparison.OrdinalIgnoreCase));

                    if (diagItem != null)
                    {
                        item.QuantityReceived += diagItem.Quantity;
                        item.UpdatedAt = DateTimeOffset.UtcNow;
                        item.UpdatedBy = userId;
                    }
                }

                // Recalculate status
                bool anyReceived = po.Items.Any(i => i.QuantityReceived > 0);
                bool allFullyReceived = po.Items.All(i => i.QuantityReceived >= i.QuantityOrdered);

                var poBefore = new { po.Status };
                if (allFullyReceived) po.Status = PurchaseOrderStatus.FullyReceived;
                else if (anyReceived) po.Status = PurchaseOrderStatus.PartiallyReceived;

                await _audit.LogAsync(tenantId, "purchase_order.received_update", "PurchaseOrder", po.Id, userId, po.BranchId,
                    before: poBefore, after: new { po.Status }, cancellationToken: cancellationToken);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "stock.import.confirmed", "SupplierInvoice", invoice.Id, userId, dto.BranchId,
            after: new { invoice.Id, invoice.InvoiceNumber, invoice.AccessKey }, cancellationToken: cancellationToken);

        return Ok(invoice);
    }

    private async Task<(List<XmlItemDiagnostic> Diagnostics, List<DiscrepancyDiagnostic> Discrepancies)> GenerateDiagnosticsAsync(
        Guid tenantId, Guid branchId, ParsedNfe nfe, Guid? purchaseOrderId, CancellationToken cancellationToken)
    {
        var diagnostics = new List<XmlItemDiagnostic>();
        var discrepancies = new List<DiscrepancyDiagnostic>();

        PurchaseOrder? po = null;
        if (purchaseOrderId.HasValue)
        {
            po = await _db.PurchaseOrders
                .Include(p => p.Items)
                .FirstOrDefaultAsync(p => p.Id == purchaseOrderId.Value && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);
        }

        foreach (var xmlItem in nfe.Items)
        {
            // 1. Try matching by barcode
            Product? matchedProduct = null;
            if (!string.IsNullOrEmpty(xmlItem.Barcode))
            {
                matchedProduct = await _db.ProductBarcodes
                    .Include(pb => pb.Product)
                    .Where(pb => pb.TenantId == tenantId && pb.Barcode == xmlItem.Barcode)
                    .Select(pb => pb.Product)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            // 2. Try matching by ManufacturerCode in Frame
            if (matchedProduct == null && !string.IsNullOrEmpty(xmlItem.Code))
            {
                matchedProduct = await _db.Frames
                    .Include(f => f.Product)
                    .Where(f => f.TenantId == tenantId && f.ManufacturerCode == xmlItem.Code && f.DeletedAt == null)
                    .Select(f => f.Product)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            var suggestedSku = matchedProduct?.Sku ?? $"AUTO-SKU-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";

            var diag = new XmlItemDiagnostic
            {
                Code = xmlItem.Code,
                Barcode = xmlItem.Barcode,
                Description = xmlItem.Description,
                Quantity = xmlItem.Quantity,
                UnitCost = xmlItem.UnitCost,
                MatchedProductId = matchedProduct?.Id,
                MatchedProductName = matchedProduct?.Name,
                SuggestedSku = suggestedSku
            };
            diagnostics.Add(diag);

            // Cost discrepancy verification
            if (matchedProduct != null && matchedProduct.Cost.HasValue && matchedProduct.Cost.Value != xmlItem.UnitCost)
            {
                discrepancies.Add(new DiscrepancyDiagnostic
                {
                    ProductId = matchedProduct.Id,
                    Type = "cost",
                    ExpectedValue = matchedProduct.Cost.Value.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    ReceivedValue = xmlItem.UnitCost.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    Description = $"Divergência de custo para '{matchedProduct.Name}': esperado R$ {matchedProduct.Cost.Value:F2}, recebido R$ {xmlItem.UnitCost:F2} no XML."
                });
            }

            // Purchase Order discrepancies
            if (po != null)
            {
                var poItem = po.Items.FirstOrDefault(i => 
                    (i.ProductId.HasValue && i.ProductId == matchedProduct?.Id) || 
                    i.Description.Equals(xmlItem.Description, StringComparison.OrdinalIgnoreCase));

                if (poItem != null)
                {
                    if (poItem.QuantityOrdered != xmlItem.Quantity)
                    {
                        discrepancies.Add(new DiscrepancyDiagnostic
                        {
                            ProductId = matchedProduct?.Id,
                            PurchaseOrderItemId = poItem.Id,
                            Type = "quantity",
                            ExpectedValue = poItem.QuantityOrdered.ToString("F4", System.Globalization.CultureInfo.InvariantCulture),
                            ReceivedValue = xmlItem.Quantity.ToString("F4", System.Globalization.CultureInfo.InvariantCulture),
                            Description = $"Divergência de quantidade para '{xmlItem.Description}': pedido {poItem.QuantityOrdered:F4}, recebido {xmlItem.Quantity:F4}."
                        });
                    }

                    if (poItem.UnitCost != xmlItem.UnitCost)
                    {
                        discrepancies.Add(new DiscrepancyDiagnostic
                        {
                            ProductId = matchedProduct?.Id,
                            PurchaseOrderItemId = poItem.Id,
                            Type = "cost",
                            ExpectedValue = poItem.UnitCost.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                            ReceivedValue = xmlItem.UnitCost.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                            Description = $"Divergência de custo contra pedido para '{xmlItem.Description}': esperado R$ {poItem.UnitCost:F2}, recebido R$ {xmlItem.UnitCost:F2}."
                        });
                    }
                }
                else
                {
                    discrepancies.Add(new DiscrepancyDiagnostic
                    {
                        ProductId = matchedProduct?.Id,
                        Type = "product_match",
                        ExpectedValue = "Vinculado",
                        ReceivedValue = "Não Vinculado",
                        Description = $"Item do XML '{xmlItem.Description}' não consta na Ordem de Compra informada."
                    });
                }
            }
        }

        return (diagnostics, discrepancies);
    }

    private static ParsedNfe ParseSimulatedXml(string xmlContent)
    {
        var doc = XDocument.Parse(xmlContent);
        var nfe = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "infNFe");
        if (nfe == null) throw new ArgumentException("Formato do XML da NFe inválido.");

        var emit = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "emit");
        var ide = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "ide");
        var prot = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "infProt");

        var number = ide?.Descendants().FirstOrDefault(e => e.Name.LocalName == "nNF")?.Value 
            ?? throw new ArgumentException("Número da NF não encontrado.");
        var accessKey = prot?.Descendants().FirstOrDefault(e => e.Name.LocalName == "chNFe")?.Value 
            ?? doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "chNFe")?.Value 
            ?? throw new ArgumentException("Chave de acesso não encontrada.");
        var issueDateStr = ide?.Descendants().FirstOrDefault(e => e.Name.LocalName == "dhEmi")?.Value 
            ?? throw new ArgumentException("Data de emissão não encontrada.");
        var totalAmountStr = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "vNF")?.Value 
            ?? doc.Descendants().Where(e => e.Name.LocalName == "vProd").Select(e => decimal.Parse(e.Value, System.Globalization.CultureInfo.InvariantCulture)).Sum().ToString(System.Globalization.CultureInfo.InvariantCulture);

        var parsed = new ParsedNfe
        {
            InvoiceNumber = number,
            AccessKey = accessKey,
            IssueDate = DateTime.Parse(issueDateStr),
            TotalAmount = decimal.Parse(totalAmountStr, System.Globalization.CultureInfo.InvariantCulture),
            SupplierCnpj = emit?.Descendants().FirstOrDefault(e => e.Name.LocalName == "CNPJ")?.Value 
                ?? throw new ArgumentException("CNPJ do emissor não encontrado."),
            SupplierName = emit?.Descendants().FirstOrDefault(e => e.Name.LocalName == "xNome")?.Value 
                ?? "Fornecedor Desconhecido",
            SupplierIe = emit?.Descendants().FirstOrDefault(e => e.Name.LocalName == "IE")?.Value,
            SupplierAddress = emit?.Descendants().FirstOrDefault(e => e.Name.LocalName == "xLgr")?.Value
        };

        foreach (var det in doc.Descendants().Where(e => e.Name.LocalName == "det"))
        {
            var prod = det.Descendants().FirstOrDefault(e => e.Name.LocalName == "prod");
            if (prod == null) continue;

            parsed.Items.Add(new ParsedNfeItem
            {
                Code = prod.Descendants().FirstOrDefault(e => e.Name.LocalName == "cProd")?.Value,
                Barcode = prod.Descendants().FirstOrDefault(e => e.Name.LocalName == "cEAN")?.Value,
                Description = prod.Descendants().FirstOrDefault(e => e.Name.LocalName == "xProd")?.Value ?? "Produto sem descrição",
                Quantity = decimal.Parse(prod.Descendants().FirstOrDefault(e => e.Name.LocalName == "qCom")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                UnitCost = decimal.Parse(prod.Descendants().FirstOrDefault(e => e.Name.LocalName == "vUnCom")?.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture)
            });
        }

        return parsed;
    }
}

public sealed class ImportXmlDto
{
    public string XmlContent { get; set; } = string.Empty;
    public Guid? PurchaseOrderId { get; set; }
    public Guid BranchId { get; set; }
}

internal class ParsedNfe
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public string AccessKey { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string SupplierCnpj { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public string? SupplierIe { get; set; }
    public string? SupplierAddress { get; set; }
    public List<ParsedNfeItem> Items { get; set; } = new();
}

internal class ParsedNfeItem
{
    public string? Code { get; set; }
    public string? Barcode { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
}

public class XmlItemDiagnostic
{
    public string? Code { get; set; }
    public string? Barcode { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public Guid? MatchedProductId { get; set; }
    public string? MatchedProductName { get; set; }
    public string SuggestedSku { get; set; } = string.Empty;
}

public class DiscrepancyDiagnostic
{
    public Guid? ProductId { get; set; }
    public Guid? PurchaseOrderItemId { get; set; }
    public string Type { get; set; } = string.Empty; // quantity, cost, product_match
    public string ExpectedValue { get; set; } = string.Empty;
    public string ReceivedValue { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
