using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class PurchaseEfectivationPhase45Tests : PostgresTestBase
    {
        [Fact]
        public async Task PostReconciliation_Success_GeneratesPayablesAndMovements()
        {
            var tenantId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var supplierId = Guid.NewGuid();

            await using var context = CreateContext();

            var tenant = new Tenant { Id = tenantId, Name = "Test Tenant" };
            context.Tenants.Add(tenant);

            var product = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Product 1" };
            context.Products.Add(product);
            
            var branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Test Branch" };
            context.Branches.Add(branch);
            
            var warehouseId = Guid.NewGuid();
            var warehouse = new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branch.Id, Name = "Default Warehouse" };
            context.Warehouses.Add(warehouse);

            var supplier = new Supplier
            {
                Id = supplierId,
                TenantId = tenantId,
                Name = "Test Supplier"
            };
            context.Suppliers.Add(supplier);

            var plan = new PurchaseFinancialPlan
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Status = "CONFIRMED",
                Version = 1,
                GrossAmount = 1000m,
                NetPayableAmount = 1000m,
                InstallmentCount = 1
            };

            plan.Installments.Add(new PurchaseFinancialInstallment
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseFinancialPlanId = plan.Id,
                Sequence = 1,
                Amount = 1000m,
                DueDate = DateTimeOffset.UtcNow.AddDays(30)
            });

            var rec = new PurchaseReconciliation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branch.Id,
                SupplierId = supplierId,
                Number = "CONF-001",
                Status = "READY_TO_POST",
                CostCompositionStatus = "CONFIRMED",
                Version = 1,
                FinancialPlan = plan
            };

            rec.Items.Add(new PurchaseReconciliationItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseReconciliationId = rec.Id,
                ProductId = product.Id,
                RecognizedQuantity = 10,
                BonusQuantity = 2,
                FinalUnitCost = 83.33m,
                FinalItemAcquisitionCost = 1000m
            });

            context.PurchaseReconciliations.Add(rec);
            await context.SaveChangesAsync();

            var service = new PurchaseEfectivationService(context);

            var idempotencyKey = Guid.NewGuid().ToString();

            // Act
            await service.PostReconciliationAsync(tenantId, rec.Id, 1, userId, idempotencyKey, CancellationToken.None);

            // Assert
            var updatedRec = await context.PurchaseReconciliations.FindAsync(rec.Id);
            Assert.Equal("POSTED", updatedRec.Status);

            var payables = await context.FinancialPayables
                .Where(p => p.Source == "PURCHASE_RECONCILIATION")
                .ToListAsync();
            Assert.Single(payables);
            Assert.Equal(1000m, payables.First().Amount);
            Assert.Contains("CONF-001", payables.First().Description);

            var movements = await context.StockMovements
                .Where(m => m.ReferenceId == rec.Id && m.ReferenceType == "PURCHASE_RECONCILIATION")
                .ToListAsync();
            Assert.Single(movements);
            Assert.Equal(12, movements.First().PhysicalDelta); // 10 + 2 bonus
            Assert.Equal("IN", movements.First().MovementType);
            Assert.Equal(product.Id, movements.First().ProductId);
        }

        [Fact]
        public async Task ReverseReconciliation_Success_ReversesPayablesAndMovements()
        {
            var tenantId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var supplierId = Guid.NewGuid();
            
            await using var context = CreateContext();

            var tenant = new Tenant { Id = tenantId, Name = "Test Tenant" };
            context.Tenants.Add(tenant);

            var supplier = new Supplier
            {
                Id = supplierId,
                TenantId = tenantId,
                Name = "Test Supplier"
            };
            context.Suppliers.Add(supplier);

            var branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Test Branch 2" };
            context.Branches.Add(branch);
            
            var warehouseId = Guid.NewGuid();
            var warehouse = new Warehouse { Id = warehouseId, TenantId = tenantId, BranchId = branch.Id, Name = "Default Warehouse" };
            context.Warehouses.Add(warehouse);

            var rec = new PurchaseReconciliation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branch.Id,
                SupplierId = supplier.Id,
                Status = "POSTED",
                Version = 2,
                Number = "CONF-002"
            };

            var productId = Guid.NewGuid();
            var product = new Product { Id = productId, TenantId = tenantId, Name = "Product 2" };
            context.Products.Add(product);
            
            rec.Items.Add(new PurchaseReconciliationItem
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                PurchaseReconciliationId = rec.Id,
                ProductId = productId,
                RecognizedQuantity = 5,
                BonusQuantity = 0,
                FinalUnitCost = 100m,
                FinalItemAcquisitionCost = 500m
            });

            context.PurchaseReconciliations.Add(rec);

            var payable = new FinancialPayable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branch.Id,
                SupplierId = supplier.Id,
                Source = "PURCHASE_RECONCILIATION",
                Status = "open",
                Description = "CONF-002-1",
                Amount = 500m
            };
            context.FinancialPayables.Add(payable);

            var movement = new StockMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branch.Id,
                ReferenceId = rec.Id,
                ReferenceType = "PURCHASE_RECONCILIATION",
                MovementType = "IN",
                PhysicalDelta = 5,
                ProductId = productId,
                WarehouseId = warehouseId
            };
            context.StockMovements.Add(movement);

            await context.SaveChangesAsync();

            var service = new PurchaseEfectivationService(context);

            // Act
            await service.ReverseReconciliationAsync(tenantId, rec.Id, 2, "Wrong amounts", userId, CancellationToken.None);

            // Assert
            var updatedRec = await context.PurchaseReconciliations.FindAsync(rec.Id);
            Assert.Equal("REVERSED", updatedRec.Status);

            var canceledPayable = await context.FinancialPayables.FirstOrDefaultAsync(p => p.Id == payable.Id);
            Assert.NotNull(canceledPayable);
            Assert.Equal("canceled", canceledPayable.Status);

            var reversalMovements = await context.StockMovements
                .Where(m => m.ReferenceId == rec.Id && m.ReferenceType == "RECONCILIATION_REVERSAL")
                .ToListAsync();
            Assert.Single(reversalMovements);
            Assert.Equal(5, reversalMovements.First().PhysicalDelta);
            Assert.Equal("OUT", reversalMovements.First().MovementType);
        }
    }
}
