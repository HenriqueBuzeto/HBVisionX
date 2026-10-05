using System;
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
    public class PurchaseCostCompositionZeroImpactTests : PostgresTestBase
    {
        [Fact]
        public async Task ConfirmCostComposition_ShouldHaveZeroImpactOnFinancialAndStockEntities()
        {
            // Arrange
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var supplierId = Guid.NewGuid();
            var supplierInvoiceId = Guid.NewGuid();
            var productId = Guid.NewGuid();
            var purchaseOrderId = Guid.NewGuid();
            
            var db = CreateContext();
            
            var tenant = new Tenant { Id = tenantId, Name = "Test Tenant" };
            db.Tenants.Add(tenant);
            
            var branch = new Branch { Id = branchId, TenantId = tenantId, Name = "Test Branch" };
            db.Branches.Add(branch);
            
            var warehouseId = Guid.NewGuid();
            var warehouse = new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branchId, Name = "Test Warehouse" };
            db.Warehouses.Add(warehouse);
            
            var supplier = new Supplier { Id = supplierId, TenantId = tenantId, Name = "A", Document = "00000000000000" };
            db.Suppliers.Add(supplier);

            var order = new PurchaseOrder
            {
                Id = purchaseOrderId,
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplierId,
                Status = PurchaseOrderStatus.PartiallyReceived
            };
            db.PurchaseOrders.Add(order);

            var product = new Product
            {
                Id = productId,
                TenantId = tenantId,
                Name = "Test Product"
            };
            db.Products.Add(product);

            var stockBalance = new StockBalance
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                WarehouseId = warehouseId,
                ProductId = productId,
                PhysicalQuantity = 100
            };
            db.StockBalances.Add(stockBalance);

            var invoice = new SupplierInvoice
            {
                Id = supplierInvoiceId,
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplierId,
                PurchaseOrderId = purchaseOrderId,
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
                ProductId = productId,
                RecognizedQuantity = 10,
                RecognizedUnitPrice = 100, // Total 1000
                BonusQuantity = 2,
                TotalWeightSnapshot = 5
            };
            db.PurchaseReconciliationItems.Add(item);

            await db.SaveChangesAsync();
            db.ChangeTracker.Clear(); // Ensure fresh entity is loaded by the service

            // Take pre-confirmation snapshots of counts
            int payablesBefore = await db.Set<FinancialPayable>().CountAsync();
            int stockMovementsBefore = await db.StockMovements.CountAsync();
            int stockBalancesBefore = await db.StockBalances.CountAsync();
            int stockLocationBalancesBefore = await db.StockLocationBalances.CountAsync();
            int cashMovementsBefore = await db.CashMovements.CountAsync();
            var physicalQtyBefore = (await db.StockBalances.FirstAsync(sb => sb.ProductId == productId)).PhysicalQuantity;
            var orderStatusBefore = (await db.PurchaseOrders.FirstAsync(o => o.Id == purchaseOrderId)).Status;

            var engine = new PurchaseCostApportionmentEngine();
            var service = new PurchaseReconciliationService(db, new PurchaseReconciliationDivergenceEngine(), engine, Microsoft.Extensions.Logging.Abstractions.NullLogger<PurchaseReconciliationService>.Instance);

            // Act 1: Apply Allocation and Recalculate
            try
            {
                await service.ApplyCostAllocationAsync(
                    tenantId, reconciliation.Id, "FREIGHT", "BY_VALUE", 100, 1, null, CancellationToken.None);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                var entry = ex.Entries.Single();
                var dbValues = await entry.GetDatabaseValuesAsync();
                var dbValuesStr = dbValues != null ? string.Join(", ", dbValues.Properties.Select(p => $"{p.Name}={dbValues[p]}")) : "NULL";
                throw new Exception($"Concurrency mismatch. Entity: {entry.Entity.GetType().Name}. Current values: {string.Join(", ", entry.CurrentValues.Properties.Select(p => $"{p.Name}={entry.CurrentValues[p]}"))}. DB values: {dbValuesStr}", ex);
            }
            await service.RecalculateCostCompositionAsync(
                tenantId, reconciliation.Id, 2, CancellationToken.None);

            var recCalculated = await db.Set<PurchaseReconciliation>().AsNoTracking().FirstAsync(r => r.Id == reconciliation.Id);
            
            // Act 2: Confirm Cost Composition
            await service.ConfirmCostCompositionAsync(
                tenantId, reconciliation.Id, 3, recCalculated.CostCompositionHash, "idem_1", Guid.NewGuid(), CancellationToken.None);

            // Assert
            int payablesAfter = await db.Set<FinancialPayable>().CountAsync();
            int stockMovementsAfter = await db.StockMovements.CountAsync();
            int stockBalancesAfter = await db.StockBalances.CountAsync();
            int stockLocationBalancesAfter = await db.StockLocationBalances.CountAsync();
            int cashMovementsAfter = await db.CashMovements.CountAsync();
            var physicalQtyAfter = (await db.StockBalances.FirstAsync(sb => sb.ProductId == productId)).PhysicalQuantity;
            var orderStatusAfter = (await db.PurchaseOrders.FirstAsync(o => o.Id == purchaseOrderId)).Status;

            Assert.Equal(payablesBefore, payablesAfter);

            Assert.Equal(stockMovementsBefore, stockMovementsAfter);
            Assert.Equal(stockBalancesBefore, stockBalancesAfter);
            Assert.Equal(stockLocationBalancesBefore, stockLocationBalancesAfter);
            Assert.Equal(cashMovementsBefore, cashMovementsAfter);
            Assert.Equal(physicalQtyBefore, physicalQtyAfter);
            Assert.Equal(orderStatusBefore, orderStatusAfter);
            Assert.NotEqual(PurchaseOrderStatus.Completed, orderStatusAfter);
            Assert.NotEqual(PurchaseOrderStatus.ClosedWithPendingBalance, orderStatusAfter);
        }
    }
}
