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
    public class PurchaseReconciliationWorkflowPostgresTests : PostgresTestBase
    {
        private readonly Guid _tenantId = Guid.NewGuid();
        private readonly Guid _branchId = Guid.NewGuid();

        private async Task<(Guid ReconciliationId, Guid DivergenceId)> SeedReconciliationWithDivergenceAsync(
            string divergenceCategory, string severity, bool blocksApproval, PurchaseReceiptStatus receiptStatus = PurchaseReceiptStatus.Posted)
        {
            using var db = CreateContext();

            var invoiceId = Guid.NewGuid();
            var supplierId = Guid.NewGuid();

            var supplier = new Supplier { Id = supplierId, TenantId = _tenantId, Name = "Test", Document = "123" };
            db.Suppliers.Add(supplier);

            var invoice = new SupplierInvoice
            {
                Id = invoiceId,
                TenantId = _tenantId,
                BranchId = _branchId,
                SupplierId = supplierId,
                AccessKey = "35230912345678901234550010000000011234567890",
                Status = "PROCESSED"
            };
            db.SupplierInvoices.Add(invoice);

            var reconciliationId = Guid.NewGuid();
            var reconciliation = new PurchaseReconciliation
            {
                Id = reconciliationId,
                TenantId = _tenantId,
                BranchId = _branchId,
                SupplierInvoiceId = invoiceId,
                SupplierId = supplierId,
                Status = "DIVERGENT",
                Number = "REC-TST",
                Version = 1,
                ReconciliationCycle = 1
            };
            db.PurchaseReconciliations.Add(reconciliation);

            var divergenceId = Guid.NewGuid();
            var divergence = new PurchaseReconciliationDivergence
            {
                Id = divergenceId,
                TenantId = _tenantId,
                PurchaseReconciliationId = reconciliationId,
                Code = "DIV_001",
                Category = divergenceCategory,
                Severity = severity,
                Status = "OPEN",
                BlocksApproval = blocksApproval,
                IsActive = true,
                SourceVersion = 1
            };
            db.PurchaseReconciliationDivergences.Add(divergence);
            
            var receiptId = Guid.NewGuid();
            var receipt = new PurchaseReceipt
            {
                Id = receiptId,
                TenantId = _tenantId,
                BranchId = _branchId,
                SourceType = "MANUAL",
                Status = receiptStatus,
                ReceiptNumber = $"RCT-WF-{Guid.NewGuid().ToString().Substring(0,8)}"
            };
            db.PurchaseReceipts.Add(receipt);

            var receiptLink = new PurchaseReconciliationReceipt
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantId,
                BranchId = _branchId,
                PurchaseReconciliationId = reconciliationId,
                PurchaseReceiptId = receiptId,
                IsActive = true
            };
            db.PurchaseReconciliationReceipts.Add(receiptLink);

            await db.SaveChangesAsync();

            return (reconciliationId, divergenceId);
        }

        [Fact]
        public async Task ResolveDivergenceAsync_Valid_ShouldResolveAndIncrementVersion()
        {
            var (reconciliationId, divergenceId) = await SeedReconciliationWithDivergenceAsync("QUANTITY", "WARNING", false);

            using var db = CreateContext();
            var service = new PurchaseReconciliationService(
                db,
                new PurchaseReconciliationDivergenceEngine(),
                new PurchaseCostApportionmentEngine(),
                new NullLogger<PurchaseReconciliationService>());

            var result = await service.ResolveDivergenceAsync(
                _tenantId, _branchId, reconciliationId, divergenceId, 1, "MANUAL_FIX", "Fixed physical count", Guid.NewGuid(), "idemp1", CancellationToken.None);

            Assert.True(result.Success);
            Assert.Equal(2, result.NewVersion);

            var div = await db.PurchaseReconciliationDivergences.FirstAsync(d => d.Id == divergenceId);
            Assert.Equal("RESOLVED", div.Status);
            Assert.Equal("MANUAL_FIX", div.ResolutionType);
            Assert.NotNull(div.ResolvedAt);
        }

        [Fact]
        public async Task OverrideDivergenceAsync_StructuralError_ShouldThrow()
        {
            var (reconciliationId, divergenceId) = await SeedReconciliationWithDivergenceAsync("STRUCTURAL_ERROR", "CRITICAL", true);

            using var db = CreateContext();
            var service = new PurchaseReconciliationService(
                db,
                new PurchaseReconciliationDivergenceEngine(),
                new PurchaseCostApportionmentEngine(),
                new NullLogger<PurchaseReconciliationService>());

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.OverrideDivergenceAsync(
                    _tenantId, _branchId, reconciliationId, divergenceId, 1, "IGNORE", "Accepting structural error", Guid.NewGuid(), "idemp2", CancellationToken.None));
            
            Assert.Equal("Cannot override a structural error.", ex.Message);
        }

        [Fact]
        public async Task SubmitForApprovalAsync_WithOpenCriticalDivergence_ShouldThrow()
        {
            var (reconciliationId, divergenceId) = await SeedReconciliationWithDivergenceAsync("QUANTITY", "CRITICAL", true);

            using var db = CreateContext();
            var service = new PurchaseReconciliationService(
                db,
                new PurchaseReconciliationDivergenceEngine(),
                new PurchaseCostApportionmentEngine(),
                new NullLogger<PurchaseReconciliationService>());

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SubmitForApprovalAsync(
                    _tenantId, _branchId, reconciliationId, 1, Guid.NewGuid(), "idemp3", CancellationToken.None));
            
            Assert.Equal("Cannot submit. There are blocking divergences open.", ex.Message);
        }

        [Fact]
        public async Task SubmitForApprovalAsync_WithIncompleteReceipt_ShouldThrow()
        {
            var (reconciliationId, divergenceId) = await SeedReconciliationWithDivergenceAsync("QUANTITY", "WARNING", false, PurchaseReceiptStatus.Draft);

            using var db = CreateContext();
            var service = new PurchaseReconciliationService(
                db,
                new PurchaseReconciliationDivergenceEngine(),
                new PurchaseCostApportionmentEngine(),
                new NullLogger<PurchaseReconciliationService>());

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SubmitForApprovalAsync(
                    _tenantId, _branchId, reconciliationId, 1, Guid.NewGuid(), "idemp4", CancellationToken.None));
            
            Assert.Equal("Cannot submit. There are incomplete physical receipts.", ex.Message);
        }

        [Fact]
        public async Task SubmitForApprovalAsync_Valid_ShouldChangeStatusToPendingApproval()
        {
            var (reconciliationId, divergenceId) = await SeedReconciliationWithDivergenceAsync("QUANTITY", "WARNING", false);

            using var db = CreateContext();
            var service = new PurchaseReconciliationService(
                db,
                new PurchaseReconciliationDivergenceEngine(),
                new PurchaseCostApportionmentEngine(),
                new NullLogger<PurchaseReconciliationService>());

            // First resolve it so it's not open if it's blocking (though warning is not blocking, but it's good practice)
            await service.ResolveDivergenceAsync(
                _tenantId, _branchId, reconciliationId, divergenceId, 1, "FIXED", "Ok", Guid.NewGuid(), "idemp5", CancellationToken.None);

            var result = await service.SubmitForApprovalAsync(
                _tenantId, _branchId, reconciliationId, 2, Guid.NewGuid(), "idemp6", CancellationToken.None);

            Assert.True(result.Success);
            Assert.Equal("PENDING_APPROVAL", result.NewStatus);

            var rec = await db.PurchaseReconciliations.FirstAsync(r => r.Id == reconciliationId);
            Assert.Equal("PENDING_APPROVAL", rec.Status);
        }
    }
}
