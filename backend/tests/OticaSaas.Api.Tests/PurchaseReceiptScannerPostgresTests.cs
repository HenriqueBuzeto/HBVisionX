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
    public class PurchaseReceiptScannerPostgresTests
    {
        private readonly PostgresTestBase _fixture;

        public PurchaseReceiptScannerPostgresTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task ScanAsync_UnitBarcode_SavesQuantitiesAndIncrementsVersion()
        {
            // Arrange
            using var context = _fixture.CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var barcodeStr = BarcodeTestHelper.GenerateUniqueValidEan13();

            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

            context.ProductBarcodes.Add(new ProductBarcode
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProductId = productId,
                ProductVariantId = null,
                Barcode = barcodeStr,
                IsPrimary = true,
                Type = "ean"
            });

            var receipt = new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000222",
                Status = PurchaseReceiptStatus.Draft,
                Version = 1,
                Items = new List<PurchaseReceiptItem>
                {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        ProductId = productId,
                        QuantityPhysicallyReceived = 0,
                        QuantityInStockUnit = 0,
                        ConversionFactor = 12, // 1 CX = 12 UN
                        ExpectedUnitCost = 100
                    }
                }
            };
            context.PurchaseReceipts.Add(receipt);
            await context.SaveChangesAsync();

            var service = new PurchaseReceiptScannerService(context);

            // Act
            // Scan 1 unit of EAN
            var result = await service.ScanAsync(receipt.Id, barcodeStr, 1, 1, tenantId, userId, CancellationToken.None);

            // Assert
            result.ScannedQuantity.Should().Be(1);
            result.BarcodeType.Should().Be("UNIT");
            result.NewVersion.Should().Be(2);

            using var checkContext = _fixture.CreateContext();
            var updatedItem = await checkContext.PurchaseReceiptItems.FindAsync(receipt.Items.First().Id);
            updatedItem!.QuantityPhysicallyReceived.Should().BeApproximately(1m / 12m, 0.0001m);
            updatedItem.QuantityInStockUnit.Should().Be(1); // 1 unit in stock unit
        }

        [Fact]
        public async Task ScanAsync_CaseBarcode_ConvertsAndSavesQuantities()
        {
            // Arrange
            using var context = _fixture.CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var barcodeStr = BarcodeTestHelper.GenerateUniqueValidGtin14();

            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

            context.ProductBarcodes.Add(new ProductBarcode
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProductId = productId,
                ProductVariantId = null,
                Barcode = barcodeStr,
                IsPrimary = true,
                Type = "case"
            });

            var receipt = new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000111",
                Status = PurchaseReceiptStatus.Draft,
                Version = 1,
                Items = new List<PurchaseReceiptItem>
                {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        ProductId = productId,
                        QuantityPhysicallyReceived = 0,
                        QuantityInStockUnit = 0,
                        ConversionFactor = 12, // 1 CX = 12 UN
                        ExpectedUnitCost = 100
                    }
                }
            };
            context.PurchaseReceipts.Add(receipt);
            await context.SaveChangesAsync();

            var service = new PurchaseReceiptScannerService(context);

            // Act
            // Scan 1 case (which contains 12 units)
            var result = await service.ScanAsync(receipt.Id, barcodeStr, 1, 1, tenantId, userId, CancellationToken.None);

            // Assert
            result.ScannedQuantity.Should().Be(1);
            result.BarcodeType.Should().Be("CASE");
            result.AddedStockQuantity.Should().Be(12);

            using var checkContext = _fixture.CreateContext();
            var updatedItem = await checkContext.PurchaseReceiptItems.FindAsync(receipt.Items.First().Id);
            updatedItem!.QuantityPhysicallyReceived.Should().Be(1); // 1 physical CX
            updatedItem.QuantityInStockUnit.Should().Be(12); // 12 units
        }

        [Fact]
        public async Task ScanAsync_InternalCode_SavesQuantities()
        {
            // Arrange
            using var context = _fixture.CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var barcodeStr = $"INT-{Guid.NewGuid():N}"; // valid internal code

            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

            context.ProductBarcodes.Add(new ProductBarcode
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProductId = productId,
                ProductVariantId = null,
                Barcode = barcodeStr,
                IsPrimary = true,
                Type = "internal"
            });

            var receipt = new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000444",
                Status = PurchaseReceiptStatus.Draft,
                Version = 1,
                Items = new List<PurchaseReceiptItem>
                {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        ProductId = productId,
                        QuantityPhysicallyReceived = 0,
                        QuantityInStockUnit = 0,
                        ConversionFactor = 1,
                        ExpectedUnitCost = 100
                    }
                }
            };
            context.PurchaseReceipts.Add(receipt);
            await context.SaveChangesAsync();

            var service = new PurchaseReceiptScannerService(context);

            // Act
            var result = await service.ScanAsync(receipt.Id, barcodeStr, 5, 1, tenantId, userId, CancellationToken.None);

            // Assert
            result.ScannedQuantity.Should().Be(5);
            result.BarcodeType.Should().Be("UNIT"); // Internal codes default to unit scale

            using var checkContext = _fixture.CreateContext();
            var updatedItem = await checkContext.PurchaseReceiptItems.FindAsync(receipt.Items.First().Id);
            updatedItem!.QuantityInStockUnit.Should().Be(5);
        }

        [Fact]
        public async Task ScanAsync_MalformedBarcode_ThrowsKeyNotFoundException()
        {
            // Arrange
            using var context = _fixture.CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var barcodeStr = "MALFORMED-123";

            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

            var receipt = new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000555",
                Status = PurchaseReceiptStatus.Draft,
                Version = 1,
                Items = new List<PurchaseReceiptItem>
                {
                    new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, ExpectedUnitCost = 100 }
                }
            };
            context.PurchaseReceipts.Add(receipt);
            await context.SaveChangesAsync();

            var service = new PurchaseReceiptScannerService(context);

            // Act
            Func<Task> action = async () => await service.ScanAsync(receipt.Id, barcodeStr, 1, 1, tenantId, userId, CancellationToken.None);

            // Assert
            await action.Should().ThrowAsync<KeyNotFoundException>()
                .WithMessage("*não cadastrado*");
        }

        [Fact]
        public async Task ScanAsync_InvalidCheckDigit_ThrowsKeyNotFoundException()
        {
            // Arrange
            using var context = _fixture.CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var barcodeStr = BarcodeTestHelper.GenerateInvalidCheckDigitEan13();

            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

            var receipt = new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000666",
                Status = PurchaseReceiptStatus.Draft,
                Version = 1,
                Items = new List<PurchaseReceiptItem>
                {
                    new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, ExpectedUnitCost = 100 }
                }
            };
            context.PurchaseReceipts.Add(receipt);
            await context.SaveChangesAsync();

            var service = new PurchaseReceiptScannerService(context);

            // Act
            Func<Task> action = async () => await service.ScanAsync(receipt.Id, barcodeStr, 1, 1, tenantId, userId, CancellationToken.None);

            // Assert
            await action.Should().ThrowAsync<KeyNotFoundException>();
        }

        [Fact]
        public async Task ScanAsync_VersionConflict_ThrowsInvalidOperationException()
        {
            // Arrange
            using var context = _fixture.CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var barcodeStr = BarcodeTestHelper.GenerateUniqueValidEan13();

            await PostgresTestBase.SeedRequiredRelationsAsync(context, tenantId, branchId, null, productId);

            context.ProductBarcodes.Add(new ProductBarcode
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProductId = productId,
                ProductVariantId = null,
                Barcode = barcodeStr,
                IsPrimary = true,
                Type = "ean"
            });

            var receipt = new PurchaseReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                ReceiptNumber = $"REC-{DateTime.UtcNow.Year}-000333",
                Status = PurchaseReceiptStatus.Draft,
                Version = 5, // Version in database is 5
                Items = new List<PurchaseReceiptItem>
                {
                    new() { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = productId, ExpectedUnitCost = 100 }
                }
            };
            context.PurchaseReceipts.Add(receipt);
            await context.SaveChangesAsync();

            var service = new PurchaseReceiptScannerService(context);

            // Act
            // Trying to scan using version 4 (old)
            Func<Task> action = async () => await service.ScanAsync(receipt.Id, barcodeStr, 1, 4, tenantId, userId, CancellationToken.None);

            // Assert
            await action.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage("*Conflito de versão*");
        }
    }
}
