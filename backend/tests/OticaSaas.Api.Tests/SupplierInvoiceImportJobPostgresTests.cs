using System;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests
{
    [Collection("PostgresCollection")]
    public class SupplierInvoiceImportJobPostgresTests
    {
        private readonly PostgresTestBase _fixture;

        public SupplierInvoiceImportJobPostgresTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
            using var context = _fixture.CreateContext();
            context.Database.Migrate();
        }

        [Fact]
        public async Task Insert_ImportJobWithAllLeaseFields_PersistsCorrectly()
        {
            using var db = _fixture.CreateContext();
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();

            var job = new SupplierInvoiceImportJob
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = branchId,
                Status = "PROCESSING",
                OriginalFileName = "invoice.xml",
                ContentLength = 1024,
                XmlHash = "hash123",
                StartedAt = DateTimeOffset.UtcNow,
                LockedBy = "worker-1",
                LockedAt = DateTimeOffset.UtcNow,
                LeaseExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5),
                LastHeartbeatAt = DateTimeOffset.UtcNow,
                AttemptCount = 1,
                MaxAttempts = 5
            };

            db.SupplierInvoiceImportJobs.Add(job);
            await db.SaveChangesAsync();

            var persisted = await db.SupplierInvoiceImportJobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == job.Id);
            persisted.Should().NotBeNull();
            persisted!.Status.Should().Be("PROCESSING");
            persisted.LockedBy.Should().Be("worker-1");
            persisted.AttemptCount.Should().Be(1);
            persisted.MaxAttempts.Should().Be(5);
        }
    }
}
