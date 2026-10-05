using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Tests
{
    public class PurchaseCostCompositionLifecyclePostgresTests : PostgresTestBase
    {
        [Fact]
        public async Task Lifecycle_Draft_To_Calculated_To_Confirmed()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var supplierId = Guid.NewGuid();
            var supplierInvoiceId = Guid.NewGuid();
            
            var db = CreateContext();
            
            var tenant = new Tenant { Id = tenantId, Name = "Test Tenant" };
            db.Tenants.Add(tenant);
            
            var branch = new Branch { Id = branchId, TenantId = tenantId, Name = "Test Branch" };
            db.Branches.Add(branch);
            
            var supplier = new Supplier { Id = supplierId, TenantId = tenantId, Name = "A", Document = "00000000000000" };
            db.Suppliers.Add(supplier);

            var invoice = new SupplierInvoice
            {
                Id = supplierInvoiceId,
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplierId,
                IssueDate = DateTime.UtcNow,
                InvoiceNumber = "123",
                Status = "IMPORT_COMPLETED",
                AccessKey = new string('0', 44)
            };
            db.SupplierInvoices.Add(invoice);

            var reconciliation = new PurchaseReconciliation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SupplierInvoiceId = supplierInvoiceId,
                SupplierId = supplierId,
                Status = "PENDING_COMMERCIAL_REVIEW",
                Number = "REC-001",
                Version = 1,
                CostCompositionVersion = 1,
                CostCompositionStatus = "DRAFT"
            };
            db.PurchaseReconciliations.Add(reconciliation);

            var item = new PurchaseReconciliationItem
            {
                Id = Guid.NewGuid(),
                PurchaseReconciliationId = reconciliation.Id,
                TenantId = tenantId,
                RecognizedQuantity = 10,
                RecognizedUnitPrice = 100, // Total 1000
                BonusQuantity = 2,
                TotalWeightSnapshot = 5
            };
            db.PurchaseReconciliationItems.Add(item);

            await db.SaveChangesAsync();
            db.ChangeTracker.Clear(); // Ensure fresh entity is loaded by the service

            var engine = new PurchaseCostApportionmentEngine();
            var service = new PurchaseReconciliationService(db, new PurchaseReconciliationDivergenceEngine(), engine, Microsoft.Extensions.Logging.Abstractions.NullLogger<PurchaseReconciliationService>.Instance);

            try 
            {
                // Act 1: Apply Allocation
                await service.ApplyCostAllocationAsync(
                    tenantId, reconciliation.Id, "GLOBAL_BONUS", "BY_VALUE", 100, 1, null, CancellationToken.None);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                var entry = ex.Entries.Single();
                var dbValues = await entry.GetDatabaseValuesAsync();
                var dbValuesStr = dbValues != null ? string.Join(", ", dbValues.Properties.Select(p => $"{p.Name}={dbValues[p]}")) : "NULL";
                throw new Exception($"Concurrency mismatch. Entity: {entry.Entity.GetType().Name}. Current values: {string.Join(", ", entry.CurrentValues.Properties.Select(p => $"{p.Name}={entry.CurrentValues[p]}"))}. DB values: {dbValuesStr}", ex);
            }

            // Act 2: Recalculate (Status becomes CALCULATED)
            await service.RecalculateCostCompositionAsync(
                tenantId, reconciliation.Id, 2, CancellationToken.None);

            var recCalculated = await db.Set<PurchaseReconciliation>().AsNoTracking().FirstAsync(r => r.Id == reconciliation.Id);
            Assert.Equal("CALCULATED", recCalculated.CostCompositionStatus);
            Assert.NotNull(recCalculated.CostCompositionHash);

            // Act 3: Confirm (Status becomes CONFIRMED)
            await service.ConfirmCostCompositionAsync(
                tenantId, reconciliation.Id, 3, recCalculated.CostCompositionHash, "idem", Guid.NewGuid(), CancellationToken.None);

            var recConfirmed = await db.Set<PurchaseReconciliation>().AsNoTracking().FirstAsync(r => r.Id == reconciliation.Id);
            Assert.Equal("CONFIRMED", recConfirmed.CostCompositionStatus);
            Assert.Equal(4, recConfirmed.Version);
        }

        [Fact]
        public async Task ConfirmCostComposition_WithChangedHash_ThrowsException()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var db = CreateContext();
            
            var tenant = new Tenant { Id = tenantId, Name = "Test Tenant" };
            db.Tenants.Add(tenant);
            
            var branch = new Branch { Id = branchId, TenantId = tenantId, Name = "Test Branch" };
            db.Branches.Add(branch);
            
            var supplierId = Guid.NewGuid();
            var supplier = new Supplier { Id = supplierId, TenantId = tenantId, Name = "A", Document = "00000000000000" };
            db.Suppliers.Add(supplier);
            
            var reconciliation = new PurchaseReconciliation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplierId,
                Status = "PENDING_COMMERCIAL_REVIEW",
                CostCompositionStatus = "CALCULATED",
                Version = 1,
                CostCompositionHash = "HASH_ORIGINAL"
            };
            db.PurchaseReconciliations.Add(reconciliation);
            await db.SaveChangesAsync();

            var service = new PurchaseReconciliationService(db, new PurchaseReconciliationDivergenceEngine(), new PurchaseCostApportionmentEngine(), Microsoft.Extensions.Logging.Abstractions.NullLogger<PurchaseReconciliationService>.Instance);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => 
                service.ConfirmCostCompositionAsync(tenantId, reconciliation.Id, 1, "HASH_ALTERADO", "idem", Guid.NewGuid(), CancellationToken.None)
            );
            Assert.Contains("STALE_COST_COMPOSITION", ex.Message);
        }
    }
}
