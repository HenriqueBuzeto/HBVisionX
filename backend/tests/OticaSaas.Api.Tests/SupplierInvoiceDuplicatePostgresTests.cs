using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using Xunit;

namespace OticaSaas.Api.Tests
{
    [Collection("PostgresCollection")]
    public class SupplierInvoiceDuplicatePostgresTests
    {
        private readonly PostgresTestBase _fixture;

        public SupplierInvoiceDuplicatePostgresTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
            using var context = _fixture.CreateContext();
            context.Database.Migrate();
        }

        [Fact]
        public async Task DuplicateChecks_CheckAllScenarios_EnforcesUniquenessConstraints()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();
            var userId = Guid.NewGuid();

            var mockStorage = new Mock<INfeStorageService>();
            mockStorage.Setup(s => s.StoreTemporaryAsync(tenantId, It.IsAny<byte[]>(), It.IsAny<string>(), It.IsAny<System.Threading.CancellationToken>()))
                .ReturnsAsync("temp-key");

            using var db = _fixture.CreateContext();
            var importService = new SupplierInvoiceImportService(
                db,
                mockStorage.Object,
                Microsoft.Extensions.Options.Options.Create(new NfeImportOptions()));

            var xml = "<?xml version=\"1.0\"?><nfeProc></nfeProc>";
            var bytes = Encoding.UTF8.GetBytes(xml);

            // 1. Submit fresh job
            using var stream1 = new MemoryStream(bytes);
            var jobId1 = await importService.SubmitImportJobAsync(
                tenantId, branchId, userId, "nfe.xml", bytes.Length, stream1, "idemp-1", System.Threading.CancellationToken.None);

            jobId1.Should().NotBeEmpty();

            // 2. Resubmit same idempotency key + same content -> returns same jobId
            using var stream2 = new MemoryStream(bytes);
            var jobId2 = await importService.SubmitImportJobAsync(
                tenantId, branchId, userId, "nfe.xml", bytes.Length, stream2, "idemp-1", System.Threading.CancellationToken.None);
            jobId2.Should().Be(jobId1);

            // 3. Resubmit same idempotency key + different content -> throws Conflict
            var differentBytes = Encoding.UTF8.GetBytes(xml + "<!-- diff -->");
            using var stream3 = new MemoryStream(differentBytes);
            Func<Task> act = async () => await importService.SubmitImportJobAsync(
                tenantId, branchId, userId, "nfe.xml", differentBytes.Length, stream3, "idemp-1", System.Threading.CancellationToken.None);

            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*Idempotency conflict*");
        }
    }
}
