using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests
{
    [Collection("PostgresCollection")]
    public class PurchaseReceiptStage2RegressionTests
    {
        private readonly PostgresTestBase _fixture;

        public PurchaseReceiptStage2RegressionTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task PostReceiptAsync_WithManualSource_SucceedsRegression()
        {
            using var context = _fixture.CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var warehouseId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

            context.Warehouses.Add(new Warehouse
            {
                Id = warehouseId,
                TenantId = tenantId,
                BranchId = branchId,
                Name = "Warehouse Manual Reg",
                Type = "STANDARD",
                IsActive = true
            });

            var receipt = new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000888",
                Status = PurchaseReceiptStatus.ReadyToPost,
                SourceType = "MANUAL_AUTHORIZED",
                Items = new List<PurchaseReceiptItem>
                {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        ProductId = productId,
                        QuantityInStockUnit = 5,
                        ConversionFactor = 1,
                        ExpectedUnitCost = 100,
                        Dispositions = new List<PurchaseReceiptItemDisposition>
                        {
                            new() { Id = Guid.NewGuid(), TenantId = tenantId, DispositionType = "ACCEPTED", Quantity = 5, WarehouseId = warehouseId }
                        }
                    }
                }
            };

            context.PurchaseReceipts.Add(receipt);
            await context.SaveChangesAsync();

            var stockMovementService = new OticaSaas.Application.Services.Inventory.StockMovementService(context);
            var service = new PurchaseReceiptPostingService(context, stockMovementService);

            // Act
            await service.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);

            // Assert
            using var checkContext = _fixture.CreateContext();
            var postedReceipt = await checkContext.PurchaseReceipts.FindAsync(receipt.Id);
            postedReceipt.Should().NotBeNull();
            postedReceipt!.Status.Should().Be(PurchaseReceiptStatus.Posted);
        }

        [Fact]
        public async Task PostReceiptAsync_WithSupplierInvoiceSource_ThrowsPurchaseReceiptSourceNotEnabledException()
        {
            using var context = _fixture.CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            var supplierId = Guid.NewGuid();
            var invoiceId = Guid.NewGuid();
            var invoice = new SupplierInvoice
            {
                Id = invoiceId,
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplierId,
                AccessKey = "35260712345678901234550010000000011000000009",
                InvoiceNumber = "123",
                Series = "1",
                Model = "55",
                IssueDate = DateTime.UtcNow,
                Status = "PENDING_SUPPLIER_APPROVAL",
                SchemaValidationStatus = "VALIDATED",
                SignatureStatus = "VALID",
                AuthorizationStatus = "AUTHORIZED",
                TotalProducts = 100m,
                InvoiceTotal = 100m,
                XmlHash = "hash123456789012345678901234567890123456789012345678901234567899",
                ImportedAt = DateTimeOffset.UtcNow,
                ImportedBy = Guid.NewGuid()
            };

            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, supplierId: supplierId, productId: productId);
            context.SupplierInvoices.Add(invoice);
            await context.SaveChangesAsync();

            var receipt = new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000889",
                Status = PurchaseReceiptStatus.ReadyToPost,
                SourceType = PurchaseReceiptSourceTypes.SupplierInvoice, // Use constant
                SupplierInvoiceId = invoiceId,
                Items = new List<PurchaseReceiptItem>()
            };

            context.PurchaseReceipts.Add(receipt);
            await context.SaveChangesAsync();

            var stockMovementService = new OticaSaas.Application.Services.Inventory.StockMovementService(context);
            var service = new PurchaseReceiptPostingService(context, stockMovementService);

            // Act & Assert
            Func<Task> act = async () => await service.PostReceiptAsync(receipt.Id, userId, CancellationToken.None);
            await act.Should().ThrowAsync<PurchaseReceiptSourceNotEnabledException>()
                .WithMessage("Postagem de recebimentos com origem de NF-e (XML) não é permitida nesta fase.");
        }
    }
}
