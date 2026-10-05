using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests
{
    [Collection("PostgresCollection")]
    public class PurchaseFinancialPlanPhase44Tests
    {
        private readonly PostgresTestBase _fixture;

        public PurchaseFinancialPlanPhase44Tests(PostgresTestBase fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task CalculatePlan_Success_GeneratesInstallments()
        {
            var tenantId = Guid.NewGuid();
            await using var context = _fixture.CreateContext();

            var supplier = new Supplier
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = "Test Supplier"
            };
            context.Suppliers.Add(supplier);

            var invoiceId = Guid.NewGuid();
            var invoice = new SupplierInvoice
            {
                Id = invoiceId,
                TenantId = tenantId,
                SupplierId = supplier.Id,
                Status = "PENDING_RECONCILIATION",
                BranchId = Guid.NewGuid(),
                InvoiceNumber = "INV-CALC",
                IssueDate = DateTime.UtcNow
            };
            context.SupplierInvoices.Add(invoice);

            var rec = new PurchaseReconciliation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Version = 1,
                TotalRecognizedAmount = 1000m,
                FinalAcquisitionCost = 1040m,
                RecognizedOtherExpensesAmount = 50m,
                RecognizedDiscountAmount = 10m,
                SupplierId = supplier.Id,
                SupplierInvoiceId = invoiceId,
                Status = "PENDING_COMMERCIAL_REVIEW",
                CostCompositionStatus = "CONFIRMED"
            };
            context.PurchaseReconciliations.Add(rec);
            await context.SaveChangesAsync();

            var service = new PurchaseFinancialPlanService(context);

            var firstDueDate = DateTimeOffset.UtcNow.AddDays(30);

            // Act
            await service.CalculatePlanAsync(tenantId, rec.Id, 1, "INSTALLMENTS", 3, firstDueDate, 30, null, null, null, null, CancellationToken.None);

            // Assert
            var plan = await context.PurchaseFinancialPlans
                .Include(p => p.Installments)
                .Include(p => p.History)
                .FirstOrDefaultAsync(p => p.PurchaseReconciliationId == rec.Id);

            Assert.NotNull(plan);
            Assert.Equal("CALCULATED", plan.Status);
            Assert.Equal(1000m, plan.GrossAmount);
            Assert.Equal(50m, plan.AdditionalExpensesAmount);
            Assert.Equal(10m, plan.DiscountAmount);
            Assert.Equal(1040m, plan.NetPayableAmount);
            Assert.Equal(3, plan.Installments.Count);

            var installments = plan.Installments.OrderBy(i => i.Sequence).ToList();
            Assert.Equal(346.67m, installments[0].Amount);
            Assert.Equal(346.67m, installments[1].Amount);
            Assert.Equal(346.66m, installments[2].Amount); // Residual penny

            Assert.Single(plan.History);
            Assert.Equal("PLAN_CALCULATED", plan.History.First().Action);
        }

        [Fact]
        public async Task ConfirmPlan_Success_UpdatesPlanStatus()
        {
            var tenantId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            await using var context = _fixture.CreateContext();

            var plan = new PurchaseFinancialPlan
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Version = 1,
                PlanHash = "hash123",
                Status = "CALCULATED"
            };

            var supplierId = Guid.NewGuid();
            var supplier = new Supplier
            {
                Id = supplierId,
                TenantId = tenantId,
                Name = "Test Supplier Phase44 Confirm",
                
            };
            context.Suppliers.Add(supplier);

            var invoiceId = Guid.NewGuid();
            var invoice = new SupplierInvoice
            {
                Id = invoiceId,
                TenantId = tenantId,
                SupplierId = supplierId,
                Status = "PENDING_RECONCILIATION",
                BranchId = Guid.NewGuid(), // any branch
                InvoiceNumber = "INV-CONFIRM",
                IssueDate = DateTime.UtcNow
            };
            context.SupplierInvoices.Add(invoice);

            var rec = new PurchaseReconciliation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                SupplierId = supplierId,
                SupplierInvoiceId = invoiceId,
                Status = "PENDING_COMMERCIAL_REVIEW",
                CostCompositionStatus = "CONFIRMED",
                Version = 1,
                FinancialPlan = plan
            };

            context.PurchaseReconciliations.Add(rec);
            await context.SaveChangesAsync();

            var service = new PurchaseFinancialPlanService(context);
            var idempotencyKey = Guid.NewGuid().ToString();

            // Act
            await service.ConfirmPlanAsync(tenantId, rec.Id, 1, 1, "hash123", idempotencyKey, userId, CancellationToken.None);

            // Assert
            var updatedPlan = await context.PurchaseFinancialPlans.FindAsync(plan.Id);
            Assert.Equal("CONFIRMED", updatedPlan.Status);
            Assert.Equal(2, updatedPlan.Version);
        }
    }
}
