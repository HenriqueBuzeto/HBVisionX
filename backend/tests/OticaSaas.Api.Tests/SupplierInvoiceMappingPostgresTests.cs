using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests
{
    [Collection("PostgresCollection")]
    public class SupplierInvoiceMappingPostgresTests
    {
        private readonly PostgresTestBase _fixture;

        public SupplierInvoiceMappingPostgresTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
            using var context = _fixture.CreateContext();
            context.Database.Migrate();
        }

        [Fact]
        public async Task ProductMapping_ApprovedMappingVsSuggestions_BehavesConservatively()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var supplierId = Guid.NewGuid();

            using var db = _fixture.CreateContext();
            var auditMock = new Mock<ISupplierInvoiceAuditService>();
            var mappingService = new SupplierInvoiceMappingService(db, auditMock.Object);

            await PostgresTestBase.SeedRequiredRelationsAsync(db, tenantId, branchId, null, productId);

            // Seed approved supplier
            var supplier = new Supplier { Id = supplierId, TenantId = tenantId, Name = "Supplier S/A", Document = "123_" + Guid.NewGuid().ToString("N").Substring(0, 6),  };
            db.Suppliers.Add(supplier);


            // Seed barcode
            var barcode = new ProductBarcode { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, Barcode = "7891000", IsPrimary = true };
            db.ProductBarcodes.Add(barcode);

            // Seed Invoice
            var invoice = new SupplierInvoice
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplierId,
                AccessKey = "35260812345678901234550010000123451000" + Guid.NewGuid().ToString("N").Substring(0, 6),
                InvoiceNumber = "123",
                Series = "1",
                Model = "55",
                Status = "PENDING_MAPPING"
            };
            db.SupplierInvoices.Add(invoice);

            var item1 = new SupplierInvoiceItem
            {
                Id = Guid.NewGuid(),
                SupplierInvoiceId = invoice.Id,
                ItemNumber = 1,
                SupplierProductCode = "SKU-APPROVED",
                Description = "Item approved by historical mapping",
                MappingStatus = "UNMAPPED"
            };
            var item2 = new SupplierInvoiceItem
            {
                Id = Guid.NewGuid(),
                SupplierInvoiceId = invoice.Id,
                ItemNumber = 2,
                SupplierProductCode = "SKU-SUGGESTED",
                Description = "Armacao Alpha",
                Gtin = "7891000",
                MappingStatus = "UNMAPPED"
            };
            db.SupplierInvoiceItems.Add(item1);
            db.SupplierInvoiceItems.Add(item2);

            // Seed previously approved mapping for item1
            var prevMapping = new SupplierInvoiceProductMapping
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                SupplierId = supplierId,
                SupplierProductCode = "SKU-APPROVED",
                CommercialUnit = "UN",
                ProductId = productId,
                ConversionFactor = 2.0m,
                Status = "APPROVED",
                ValidFrom = DateTimeOffset.UtcNow.AddDays(-1)
            };
            db.SupplierInvoiceProductMappings.Add(prevMapping);
            await db.SaveChangesAsync();

            // Run Mapping Service
            await mappingService.MapInvoiceItemsAsync(tenantId, invoice.Id, CancellationToken.None);

            var updatedItem1 = await db.SupplierInvoiceItems.FindAsync(item1.Id);
            updatedItem1!.MappingStatus.Should().Be("MAPPED"); // Historical approved mapping yields MAPPED
            updatedItem1.ConversionFactorSnapshot.Should().Be(2.0m);
            updatedItem1.CalculatedStockQuantity.Should().Be(updatedItem1.CommercialQuantity * 2.0m);

            var updatedItem2 = await db.SupplierInvoiceItems.FindAsync(item2.Id);
            updatedItem2!.MappingStatus.Should().Be("SUGGESTED"); // GTIN auto-match yields SUGGESTED (conservative)
            updatedItem2.MappingSourceSnapshot.Should().Be("GTIN_MATCH");

            // Snapshot isolation test: update the master mapping, item snapshot remains unaffected
            prevMapping.ConversionFactor = 5.0m;
            await db.SaveChangesAsync();

            var recheckItem1 = await db.SupplierInvoiceItems.FindAsync(item1.Id);
            recheckItem1!.ConversionFactorSnapshot.Should().Be(2.0m); // Kept 2.0m snapshot
        }
    }
}
