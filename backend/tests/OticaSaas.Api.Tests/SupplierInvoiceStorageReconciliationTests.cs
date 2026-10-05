using System;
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
    public class SupplierInvoiceStorageReconciliationTests
    {
        private readonly PostgresTestBase _fixture;

        public SupplierInvoiceStorageReconciliationTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
            using var context = _fixture.CreateContext();
            context.Database.Migrate();
        }

        [Fact]
        public async Task PromotionFails_TransitionToPromotionPending_ReconciliatorRecoversIt()
        {
            using var db = _fixture.CreateContext();
            var mockStorage = new Mock<INfeStorageService>();

            var coordinator = new SupplierInvoiceStorageCoordinator(db, mockStorage.Object);

            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var invoiceId = Guid.NewGuid();
            var jobId = Guid.NewGuid();

            // Seed job and invoice
            var job = new SupplierInvoiceImportJob
            {
                Id = jobId,
                TenantId = tenantId,
                BranchId = branchId,
                Status = "PROCESSING",
                TemporaryStorageKey = "temp-key-1",
                ContentLength = 100,
                XmlHash = "hash123_" + Guid.NewGuid().ToString("N"),
                SupplierInvoiceId = invoiceId
            };
            db.SupplierInvoiceImportJobs.Add(job);

            var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Supplier S/A", Document = "123_" + Guid.NewGuid().ToString("N").Substring(0, 6),  };
            db.Suppliers.Add(supplier);

            var invoice = new SupplierInvoice
            {
                Id = invoiceId,
                TenantId = tenantId,
                BranchId = branchId,
                SupplierId = supplier.Id,
                AccessKey = "35260812345678901234550010000123451000" + Guid.NewGuid().ToString("N").Substring(0, 6),
                InvoiceNumber = "123",
                Series = "1",
                Model = "55",
                Status = "PENDING_MAPPING"
            };
            db.SupplierInvoices.Add(invoice);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            // 1. Setup storage service to throw transitive exception during first promotion
            mockStorage.Setup(s => s.PromoteToFinalAsync(tenantId, "temp-key-1", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Transitive storage exception"));

            // 2. Call coordinator
            await coordinator.PromoteStorageAsync(tenantId, jobId, invoiceId, Guid.NewGuid(), CancellationToken.None);

            // Assert status is PROMOTION_PENDING
            var jobAfterFail = await db.SupplierInvoiceImportJobs.FindAsync(jobId);
            jobAfterFail!.Status.Should().Be("PROMOTION_PENDING");
            jobAfterFail.LastStorageError.Should().Be("Transitive storage exception");

            // 3. Setup storage service to succeed now
            mockStorage.Setup(s => s.PromoteToFinalAsync(tenantId, "temp-key-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync("final-key-1");

            // 4. Run worker logic manually
            var pendingJobs = await db.SupplierInvoiceImportJobs.Where(j => j.Status == "PROMOTION_PENDING").ToListAsync();
            foreach (var pJob in pendingJobs)
            {
                await coordinator.PromoteStorageAsync(pJob.TenantId, pJob.Id, pJob.SupplierInvoiceId!.Value, Guid.NewGuid(), CancellationToken.None);
            }

            // Assert job completed successfully
            var jobAfterReconciliation = await db.SupplierInvoiceImportJobs.FindAsync(jobId);
            jobAfterReconciliation!.Status.Should().Be("COMPLETED");
            jobAfterReconciliation.FinalStorageKey.Should().Be("final-key-1");
            jobAfterReconciliation.StorageStatus.Should().Be("PROMOTED");
        }
    }
}
