using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using OticaSaas.Api.Workers;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests
{
    [Collection("PostgresCollection")]
    public class SupplierInvoiceImportWorkerPostgresTests
    {
        private readonly PostgresTestBase _fixture;

        public SupplierInvoiceImportWorkerPostgresTests(PostgresTestBase fixture)
        {
            _fixture = fixture;
            using var context = _fixture.CreateContext();
            context.Database.Migrate();
        }

        [Fact]
        public async Task Concurrency_TwoWorkers_SingleJob_OnlyOneAcquiresAndProcesses()
        {
            var tenantId = Guid.NewGuid();
            var branchId = Guid.NewGuid();

            // 1. Insert a single queued job using the master context
            using (var initDb = _fixture.CreateContext())
            {
                var job = new SupplierInvoiceImportJob
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = branchId,
                    Status = "QUEUED",
                    OriginalFileName = "concurrency.xml",
                    ContentLength = 100,
                    XmlHash = "hashconcur",
                    StartedAt = DateTimeOffset.UtcNow,
                    AttemptCount = 0,
                    MaxAttempts = 5
                };
                initDb.SupplierInvoiceImportJobs.Add(job);
                await initDb.SaveChangesAsync();
            }

            // 2. Setup mock processor that simulates long running task
            var mockProcessor = new Mock<ISupplierInvoiceImportProcessor>();
            mockProcessor.Setup(p => p.ProcessJobAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .Returns(Task.Delay(500));

            // 3. Create two independent DI container/scopes to mimic two worker hosts
            var services1 = new ServiceCollection();
            services1.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(_fixture.ConnectionString));
            services1.AddSingleton(mockProcessor.Object);
            var provider1 = services1.BuildServiceProvider();

            var services2 = new ServiceCollection();
            services2.AddDbContext<AppDbContext>(opt => opt.UseNpgsql(_fixture.ConnectionString));
            services2.AddSingleton(mockProcessor.Object);
            var provider2 = services2.BuildServiceProvider();

            // 4. Instantiate two workers
            var loggerMock1 = new Mock<ILogger<SupplierInvoiceImportWorker>>();
            var worker1 = new SupplierInvoiceImportWorker(provider1, loggerMock1.Object);

            var loggerMock2 = new Mock<ILogger<SupplierInvoiceImportWorker>>();
            var worker2 = new SupplierInvoiceImportWorker(provider2, loggerMock2.Object);

            // 5. Run both workers concurrently targeting the same database
            var lockMethod = typeof(SupplierInvoiceImportWorker).GetMethod("ProcessNextJobAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            var task1 = (Task)lockMethod!.Invoke(worker1, new object[] { CancellationToken.None })!;
            var task2 = (Task)lockMethod!.Invoke(worker2, new object[] { CancellationToken.None })!;

            // Wait for both to complete locking execution
            await Task.WhenAny(Task.WhenAll(task1, task2), Task.Delay(10000));

            // 6. Verify that only one worker successfully locked and processed the job
            using (var checkDb = _fixture.CreateContext())
            {
                var processedJobs = await checkDb.SupplierInvoiceImportJobs
                    .Where(j => j.XmlHash == "hashconcur")
                    .AsNoTracking()
                    .ToListAsync();

                processedJobs.Should().HaveCount(1);
                var job = processedJobs.First();
                job.Status.Should().Be("PROCESSING");
                job.LockedBy.Should().NotBeNullOrEmpty();
                job.AttemptCount.Should().Be(1);
            }
        }
    }
}
