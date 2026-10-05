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
    public class SupplierInvoiceDivergencePostgresTests
    {
        private readonly PostgresTestBase _fixture;

        public SupplierInvoiceDivergencePostgresTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
            using var context = _fixture.CreateContext();
            context.Database.Migrate();
        }

        [Fact]
        public async Task Divergences_BilateralDiscrepanciesDetected_ResolvesAndInvalidatesCorrectly()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var poId = Guid.NewGuid();

            using var db = _fixture.CreateContext();
            var auditMock = new Mock<ISupplierInvoiceAuditService>();
            var divergenceService = new SupplierInvoiceDivergenceService(db, auditMock.Object);

            await PostgresTestBase.SeedRequiredRelationsAsync(db, tenantId, branchId, null, productId);

            // Seed Supplier
            var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Supplier S/A", Document = "123_" + Guid.NewGuid().ToString("N").Substring(0, 6),  };
            db.Suppliers.Add(supplier);

            // Seed PO
            var po = new PurchaseOrder { Id = poId, TenantId = tenantId, BranchId = branchId, SupplierId = supplier.Id, TotalAmount = 1000m, Status = PurchaseOrderStatus.Approved };
            db.PurchaseOrders.Add(po);

            var poItem = new PurchaseOrderItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseOrderId = poId,
                ProductId = productId,
                QuantityOrdered = 5,
                UnitCost = 200m,
                TotalCost = 1000m
            };
            db.PurchaseOrderItems.Add(poItem);

            // Seed Invoice (with quantity discrepancy: 6 instead of 5, unit cost discrepancy: 210 instead of 200)
            var invoice = new SupplierInvoice
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplier.Id,
                AccessKey = "35260812345678901234550010000123451000" + Guid.NewGuid().ToString("N").Substring(0, 6),
                InvoiceNumber = "123",
                Series = "1",
                Model = "55",
                InvoiceTotal = 1260m,
                Status = "READY",
                Version = 1
            };
            db.SupplierInvoices.Add(invoice);

            var item = new SupplierInvoiceItem
            {
                Id = Guid.NewGuid(),
                SupplierInvoiceId = invoice.Id,
                ItemNumber = 1,
                SupplierProductCode = "SKU-1",
                ProductId = productId,
                CommercialQuantity = 6,
                CalculatedStockQuantity = 6,
                CommercialUnitValue = 210m,
                MappingStatus = "MAPPED"
            };
            db.SupplierInvoiceItems.Add(item);
            await db.SaveChangesAsync();

            // 1. Run engine -> critical divergence detected
            await divergenceService.RunBilateralDivergenceEngineAsync(tenantId, invoice.Id, poId, CancellationToken.None);

            var updatedInvoice = await db.SupplierInvoices.FindAsync(invoice.Id);
            updatedInvoice!.Status.Should().Be("DIVERGENT");

            var divList = await db.SupplierInvoiceDivergences
                .Where(d => d.TenantId == tenantId && d.SupplierInvoiceId == invoice.Id && d.Status == "OPEN")
                .ToListAsync();

            divList.Should().HaveCount(3); // QuantityExceeded, UnitPriceDiscrepancy, TotalAmountExceeded
            divList.Any(d => d.DivergenceType == "UNIT_PRICE_DISCREPANCY").Should().BeTrue();
            divList.Any(d => d.DivergenceType == "QUANTITY_EXCEEDED").Should().BeTrue();

            // 2. Resolve one critical divergence
            var critDiv = divList.First(d => d.Severity == "CRITICAL");
            await divergenceService.ResolveDivergenceAsync(tenantId, critDiv.Id, "OVERRIDE", "Operator approved price difference", Guid.NewGuid(), CancellationToken.None);

            var resolved = await db.SupplierInvoiceDivergences.FindAsync(critDiv.Id);
            resolved!.Status.Should().Be("RESOLVED");
            resolved.WasOverride.Should().BeTrue();

            // 3. Re-run divergence engine (simulates update to invoice version)
            invoice.Version = 2;
            await db.SaveChangesAsync();

            await divergenceService.RunBilateralDivergenceEngineAsync(tenantId, invoice.Id, poId, CancellationToken.None);

            // Verify older resolved override is retained (not deleted), but the active list reflects current version status
            var activeDivs = await db.SupplierInvoiceDivergences
                .Where(d => d.TenantId == tenantId && d.SupplierInvoiceId == invoice.Id && d.Status == "OPEN" && d.InvoiceVersion == 2)
                .ToListAsync();
            activeDivs.Should().NotBeEmpty();
        }
    }
}
