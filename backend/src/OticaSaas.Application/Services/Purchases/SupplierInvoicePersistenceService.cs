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
    public sealed class SupplierInvoicePersistenceService : ISupplierInvoicePersistenceService
    {
        private readonly AppDbContext _db;
        private readonly ISupplierInvoiceAuditService _auditService;

        public SupplierInvoicePersistenceService(AppDbContext db, ISupplierInvoiceAuditService auditService)
        {
            _db = db;
            _auditService = auditService;
        }

        public async Task<SupplierInvoice> PersistInvoiceAsync(
            Guid tenantId,
            Guid branchId,
            ParsedNfe parsedNfe,
            string xmlHash,
            Guid? originalXmlFileId,
            SupplierResolutionResult supplierResolution,
            Guid userId,
            CancellationToken cancellationToken)
        {
            using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                // Determine initial status based on supplier validation status
                string initialStatus = "PENDING_MAPPING";
                if (!supplierResolution.IsApproved)
                {
                    initialStatus = "SUPPLIER_REVIEW_REQUIRED";
                }

                var invoice = new SupplierInvoice
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = branchId,
                    SupplierId = supplierResolution.SupplierId,
                    SupplierCandidateId = supplierResolution.SupplierCandidateId,
                    AccessKey = parsedNfe.AccessKey,
                    InvoiceNumber = parsedNfe.InvoiceNumber,
                    Series = parsedNfe.Series,
                    Model = parsedNfe.Model,
                    IssueDate = ToUtcSafe(parsedNfe.IssueDate),
                    OperationDate = ToUtcSafe(parsedNfe.OperationDate),
                    IssuerCnpj = parsedNfe.IssuerCnpj,
                    IssuerName = parsedNfe.IssuerName,
                    RecipientCnpj = parsedNfe.RecipientCnpj,
                    RecipientName = parsedNfe.RecipientName,
                    OperationNature = parsedNfe.OperationNature,
                    Purpose = parsedNfe.Purpose,
                    Status = initialStatus,
                    SchemaValidationStatus = parsedNfe.SchemaValidationStatus,
                    SignatureStatus = parsedNfe.SignatureStatus,
                    AuthorizationStatus = parsedNfe.AuthorizationStatus,
                    AuthorizationCode = parsedNfe.AuthorizationCode,
                    AuthorizationProtocol = parsedNfe.AuthorizationProtocol,
                    AuthorizationDate = ToUtcSafe(parsedNfe.AuthorizationDate),
                    TotalProducts = parsedNfe.TotalProducts,
                    FreightAmount = parsedNfe.FreightAmount,
                    InsuranceAmount = parsedNfe.InsuranceAmount,
                    DiscountAmount = parsedNfe.DiscountAmount,
                    OtherExpensesAmount = parsedNfe.OtherExpensesAmount,
                    TotalTaxes = parsedNfe.TotalTaxes,
                    InvoiceTotal = parsedNfe.InvoiceTotal,
                    XmlHash = xmlHash,
                    OriginalXmlFileId = originalXmlFileId,
                    ImportedAt = DateTimeOffset.UtcNow,
                    ImportedBy = userId,
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId,
                    UpdatedAt = DateTimeOffset.UtcNow,
                    UpdatedBy = userId,
                    Version = 1
                };

                _db.SupplierInvoices.Add(invoice);

                // Add Items
                foreach (var parsedItem in parsedNfe.Items)
                {
                    var item = new SupplierInvoiceItem
                    {
                        Id = Guid.NewGuid(),
                        SupplierInvoiceId = invoice.Id,
                        ItemNumber = parsedItem.ItemNumber,
                        SupplierProductCode = parsedItem.SupplierProductCode,
                        Description = parsedItem.Description,
                        Ncm = parsedItem.Ncm,
                        Cest = parsedItem.Cest,
                        Cfop = parsedItem.Cfop,
                        Origin = parsedItem.Origin,
                        CommercialUnit = parsedItem.CommercialUnit,
                        CommercialQuantity = parsedItem.CommercialQuantity,
                        CommercialUnitValue = parsedItem.CommercialUnitValue,
                        TaxableUnit = parsedItem.TaxableUnit,
                        TaxableQuantity = parsedItem.TaxableQuantity,
                        TaxableUnitValue = parsedItem.TaxableUnitValue,
                        Gtin = parsedItem.Gtin,
                        TaxableGtin = parsedItem.TaxableGtin,
                        ProductTotal = parsedItem.ProductTotal,
                        Discount = parsedItem.Discount,
                        Freight = parsedItem.Freight,
                        Insurance = parsedItem.Insurance,
                        OtherExpenses = parsedItem.OtherExpenses,
                        MappingStatus = "UNMAPPED",
                        ConversionFactorSnapshot = 1.0m,
                        StockUnit = parsedItem.CommercialUnit,
                        CalculatedStockQuantity = parsedItem.CommercialQuantity
                    };

                    _db.SupplierInvoiceItems.Add(item);

                    // Add Taxes for this Item
                    foreach (var parsedTax in parsedItem.Taxes)
                    {
                        var tax = new SupplierInvoiceItemTax
                        {
                            Id = Guid.NewGuid(),
                            TenantId = tenantId,
                            SupplierInvoiceItemId = item.Id,
                            TaxType = parsedTax.TaxType,
                            Cst = parsedTax.Cst,
                            Csosn = parsedTax.Csosn,
                            TaxOrigin = parsedTax.TaxOrigin,
                            BaseAmount = parsedTax.BaseAmount,
                            Rate = parsedTax.Rate,
                            TaxAmount = parsedTax.TaxAmount,
                            StBaseAmount = parsedTax.StBaseAmount,
                            StRate = parsedTax.StRate,
                            StAmount = parsedTax.StAmount,
                            AdditionalDataJson = parsedTax.AdditionalDataJson
                        };

                        _db.SupplierInvoiceItemTaxes.Add(tax);
                    }
                }

                await _db.SaveChangesAsync(cancellationToken);

                // Log transition audit history
                await _auditService.LogStatusTransitionAsync(
                    tenantId,
                    invoice.Id,
                    "",
                    initialStatus,
                    userId,
                    "Nota fiscal importada e persistida via pipeline XML.",
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);
                return invoice;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        private static DateTime ToUtcSafe(DateTime dt)
        {
            return dt.Kind == DateTimeKind.Unspecified 
                ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) 
                : dt.ToUniversalTime();
        }

        private static DateTime? ToUtcSafe(DateTime? dt)
        {
            if (!dt.HasValue) return null;
            return dt.Value.Kind == DateTimeKind.Unspecified 
                ? DateTime.SpecifyKind(dt.Value, DateTimeKind.Utc) 
                : dt.Value.ToUniversalTime();
        }
    }
}
