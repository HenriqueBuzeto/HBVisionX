using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests
{
    [Collection("PostgresCollection")]
    public class SupplierInvoiceReceiptPreparationPostgresTests
    {
        private readonly PostgresTestBase _fixture;

        public SupplierInvoiceReceiptPreparationPostgresTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
            using var context = _fixture.CreateContext();
            context.Database.Migrate();
        }

        [Fact]
        public async Task PrepareReceipt_VerifyZeroPhysicalAndFinancialMovements()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            using var db = _fixture.CreateContext();
            var generatorMock = new Mock<IPurchaseReceiptNumberGenerator>();
            generatorMock.Setup(g => g.GenerateReceiptNumberAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("PR-TEST-123_" + Guid.NewGuid().ToString("N").Substring(0, 6));

            var auditMock = new Mock<ISupplierInvoiceAuditService>();

            var prepareService = new PrepareReceiptService(db, generatorMock.Object, auditMock.Object);

            await PostgresTestBase.SeedRequiredRelationsAsync(db, tenantId, branchId, null, productId);

            // Seed approved supplier
            var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Supplier S/A", Document = "123_" + Guid.NewGuid().ToString("N").Substring(0, 6),  };
            db.Suppliers.Add(supplier);

            // Seed invoice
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
                Status = "READY"
            };
            db.SupplierInvoices.Add(invoice);

            var item = new SupplierInvoiceItem
            {
                Id = Guid.NewGuid(),
                SupplierInvoiceId = invoice.Id,
                ItemNumber = 1,
                ProductId = productId,
                CommercialUnit = "UN",
                StockUnit = "UN",
                ConversionFactorSnapshot = 1.0m,
                CommercialQuantity = 10,
                CommercialUnitValue = 150.00m,
                CalculatedStockQuantity = 10,
                MappingStatus = "MAPPED"
            };
            db.SupplierInvoiceItems.Add(item);
            await db.SaveChangesAsync();

            // 1. Check baseline db counts (should be empty for movements/finance)
            int initialStockLocationBalances = await db.StockLocationBalances.CountAsync();

            // 2. Prepare receipt (full quantity)
            var receipt = await prepareService.PrepareReceiptAsync(tenantId, invoice.Id, null, Guid.NewGuid(), CancellationToken.None);

            // 3. Assertions
            receipt.Should().NotBeNull();
            receipt.Status.Should().Be(PurchaseReceiptStatus.Draft);

            // Verify no physical stock updates were committed
            int postStockLocationBalances = await db.StockLocationBalances.CountAsync();
            postStockLocationBalances.Should().Be(initialStockLocationBalances); // delta = 0

            // Verify receipt items has 0 quantity received physically, but contains prepared quantity
            var receiptItems = await db.PurchaseReceiptItems.Where(ri => ri.PurchaseReceiptId == receipt.Id).ToListAsync();
            receiptItems.Should().HaveCount(1);
            receiptItems.First().QuantityPhysicallyReceived.Should().Be(0);
            receiptItems.First().QuantityInStockUnit.Should().Be(10); // Prepared quantity
        }

        [Fact]
        public async Task PrepareReceipt_PartialQuantities_AccumulatedCheckEnforced()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            using var db = _fixture.CreateContext();
            var generatorMock = new Mock<IPurchaseReceiptNumberGenerator>();
            generatorMock.Setup(g => g.GenerateReceiptNumberAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("PR-TEST-PARTIAL_" + Guid.NewGuid().ToString("N").Substring(0, 6));

            var auditMock = new Mock<ISupplierInvoiceAuditService>();
            var prepareService = new PrepareReceiptService(db, generatorMock.Object, auditMock.Object);

            await PostgresTestBase.SeedRequiredRelationsAsync(db, tenantId, branchId, null, productId);

            var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Supplier S/A", Document = "123_" + Guid.NewGuid().ToString("N").Substring(0, 6),  };
            db.Suppliers.Add(supplier);

            var invoice = new SupplierInvoice
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplier.Id,
                AccessKey = "35260812345678901234550010000123451000" + Guid.NewGuid().ToString("N").Substring(0, 6),
                InvoiceNumber = "124",
                Series = "1",
                Model = "55",
                Status = "READY"
            };
            db.SupplierInvoices.Add(invoice);

            var item = new SupplierInvoiceItem
            {
                Id = Guid.NewGuid(),
                SupplierInvoiceId = invoice.Id,
                ItemNumber = 1,
                ProductId = productId,
                CommercialUnit = "UN",
                StockUnit = "UN",
                ConversionFactorSnapshot = 1.0m,
                CommercialQuantity = 10,
                CalculatedStockQuantity = 10,
                MappingStatus = "MAPPED"
            };
            db.SupplierInvoiceItems.Add(item);
            await db.SaveChangesAsync();

            // 1. Prepare first partial receipt of 4 units
            var partialList1 = new List<PrepareReceiptItemQuantityDto>
            {
                new PrepareReceiptItemQuantityDto { InvoiceItemId = item.Id, QuantityToPrepare = 4 }
            };
            var receipt1 = await prepareService.PrepareReceiptAsync(tenantId, invoice.Id, partialList1, Guid.NewGuid(), CancellationToken.None);
            receipt1.Should().NotBeNull();

            // 2. Prepare second partial receipt of 7 units (should fail since 4 + 7 = 11 > 10)
            var partialList2 = new List<PrepareReceiptItemQuantityDto>
            {
                new PrepareReceiptItemQuantityDto { InvoiceItemId = item.Id, QuantityToPrepare = 7 }
            };

            Func<Task> act = async () => await prepareService.PrepareReceiptAsync(tenantId, invoice.Id, partialList2, Guid.NewGuid(), CancellationToken.None);
            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*exceeds remaining un-prepared quantity*");
        }
    }
}
