using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class PurchaseReconciliationCreationPostgresTests : PostgresTestBase
    {
        private readonly Guid _tenantId = Guid.NewGuid();
        private readonly Guid _branchId = Guid.NewGuid();

        private async Task SeedBaseDataAsync(Guid supplierInvoiceId, Guid purchaseReceiptId, string sourceType = "SUPPLIER_INVOICE")
        {
            using var db = CreateContext();
            
            var supplier = await db.Suppliers.FindAsync(Guid.Parse("11111111-1111-1111-1111-111111111111"));
            if (supplier == null)
            {
                supplier = new Supplier { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), TenantId = _tenantId, Name = "Test" };
                db.Suppliers.Add(supplier);
            }

            var invoice = await db.SupplierInvoices.FindAsync(supplierInvoiceId);
            if (invoice == null)
            {
                invoice = new SupplierInvoice 
                { 
                    Id = supplierInvoiceId, 
                    TenantId = _tenantId, 
                    BranchId = _branchId, 
                    SupplierId = supplier.Id,
                    AccessKey = "12345678901234567890123456789012345678901234",
                    Status = "IMPORT_COMPLETE"
                };
                db.SupplierInvoices.Add(invoice);
            }

            var receipt = new PurchaseReceipt
            {
                Id = purchaseReceiptId,
                TenantId = _tenantId,
                BranchId = _branchId,
                SourceType = sourceType,
                SupplierInvoiceId = supplierInvoiceId,
                Status = PurchaseReceiptStatus.Draft,
                ReceiptNumber = $"RCT-TST-{purchaseReceiptId.ToString().Substring(0, 8)}"
            };
            db.PurchaseReceipts.Add(receipt);

            await db.SaveChangesAsync();
        }

        [Fact]
        public async Task GetOrCreate_ConcurrentIdenticalCalls_ShouldCreateExactlyOne()
        {
            var invoiceId = Guid.NewGuid();
            var receiptId = Guid.NewGuid();
            await SeedBaseDataAsync(invoiceId, receiptId);

            var engine = new PurchaseReconciliationDivergenceEngine();
            
            // Contexts for threads
            using var db1 = CreateContext();
            using var db2 = CreateContext();

            var service1 = new PurchaseReconciliationService(db1, engine, new PurchaseCostApportionmentEngine(), NullLogger<PurchaseReconciliationService>.Instance);
            var service2 = new PurchaseReconciliationService(db2, engine, new PurchaseCostApportionmentEngine(), NullLogger<PurchaseReconciliationService>.Instance);

            var barrier = new Barrier(2);

            var task1 = Task.Run(async () =>
            {
                barrier.SignalAndWait();
                return await service1.GetOrCreateFromPreparedReceiptAsync(_tenantId, _branchId, invoiceId, receiptId, "IDEMP1", CancellationToken.None);
            });

            var task2 = Task.Run(async () =>
            {
                barrier.SignalAndWait();
                return await service2.GetOrCreateFromPreparedReceiptAsync(_tenantId, _branchId, invoiceId, receiptId, "IDEMP1", CancellationToken.None);
            });

            var results = await Task.WhenAll(task1, task2);

            using var verifyDb = CreateContext();
            
            var count = await verifyDb.PurchaseReconciliations.CountAsync();
            Assert.Equal(1, count); // Only one created

            var receiptsCount = await verifyDb.PurchaseReconciliationReceipts.CountAsync();
            Assert.Equal(1, receiptsCount); // Only one receipt linked (the exact same receipt ID cannot be linked twice)

            var historyCountCreation = await verifyDb.PurchaseReconciliationHistory.CountAsync(x => x.Action == "RECONCILIATION_CREATED");
            Assert.Equal(1, historyCountCreation); 

            // Assert Results DTO
            var createdResult = results.Single(x => x.WasCreated);
            var recoveredResult = results.Single(x => !x.WasCreated);

            Assert.Equal(createdResult.ReconciliationId, recoveredResult.ReconciliationId);
        }

        [Fact]
        public async Task GetOrCreate_LosingRace_ShouldClearContextTracker()
        {
            var invoiceId = Guid.NewGuid();
            var receiptId = Guid.NewGuid();
            await SeedBaseDataAsync(invoiceId, receiptId);

            // Seed manually to guarantee a win for "another process"
            using (var initDb = CreateContext())
            {
                var rec = new PurchaseReconciliation
                {
                    Id = Guid.NewGuid(),
                    TenantId = _tenantId,
                    BranchId = _branchId,
                    SupplierInvoiceId = invoiceId,
                    SupplierId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Status = "PENDING_PHYSICAL_RECEIPT",
                    ReconciliationCycle = 1,
                    Number = "REC-TST",
                    Version = 1,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                initDb.PurchaseReconciliations.Add(rec);
                await initDb.SaveChangesAsync();
            }

            var engine = new PurchaseReconciliationDivergenceEngine();
            using var db = CreateContext();
            var service = new PurchaseReconciliationService(db, engine, new PurchaseCostApportionmentEngine(), NullLogger<PurchaseReconciliationService>.Instance);

            // This will throw 23505 internally and catch it, returning the existing one
            var result = await service.GetOrCreateFromPreparedReceiptAsync(_tenantId, _branchId, invoiceId, receiptId, "IDEMP", CancellationToken.None);
            
            Assert.False(result.WasCreated); // It should have recovered it
            Assert.True(result.WasReceiptLinked); // And linked the receipt

            // Validate that we can use the db context again because it was cleared
            var newReceipt = new PurchaseReceipt { Id = Guid.NewGuid(), TenantId = _tenantId, BranchId = _branchId, SourceType = "MANUAL", Status = PurchaseReceiptStatus.Draft, ReceiptNumber = $"RCT-TST-{Guid.NewGuid().ToString().Substring(0, 8)}" };
            db.PurchaseReceipts.Add(newReceipt);
            
            // This SaveChangesAsync would fail if the PurchaseReconciliation was still tracked as Added
            await db.SaveChangesAsync(); 
        }

        [Fact]
        public async Task GetOrCreate_SecurityValidations_ShouldRejectInvalid()
        {
            var invoiceId = Guid.NewGuid();
            var receiptId = Guid.NewGuid();
            await SeedBaseDataAsync(invoiceId, receiptId, "NOT_SUPPLIER_INVOICE");

            var engine = new PurchaseReconciliationDivergenceEngine();
            using var db = CreateContext();
            var service = new PurchaseReconciliationService(db, engine, new PurchaseCostApportionmentEngine(), NullLogger<PurchaseReconciliationService>.Instance);

            // Branch Mismatch
            await Assert.ThrowsAsync<InvalidOperationException>(() => 
                service.GetOrCreateFromPreparedReceiptAsync(_tenantId, Guid.NewGuid(), invoiceId, receiptId, "ID", CancellationToken.None));

            // Tenant Mismatch
            await Assert.ThrowsAsync<InvalidOperationException>(() => 
                service.GetOrCreateFromPreparedReceiptAsync(Guid.NewGuid(), _branchId, invoiceId, receiptId, "ID", CancellationToken.None));

            // SourceType Mismatch
            await Assert.ThrowsAsync<InvalidOperationException>(() => 
                service.GetOrCreateFromPreparedReceiptAsync(_tenantId, _branchId, invoiceId, receiptId, "ID", CancellationToken.None));
        }
    }
}
