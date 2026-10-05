using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using OticaSaas.Application.Services.Purchases;
using Xunit;

namespace OticaSaas.Api.Tests
{
    public class NfeStorageServiceTests
    {
        private readonly LocalNfeStorageService _storageService;

        public NfeStorageServiceTests()
        {
            _storageService = new LocalNfeStorageService();
        }

        [Fact]
        public async Task StorageService_LifecycleTests_StorePromoteDownloadDelete()
        {
            var tenantId = Guid.NewGuid();
            var content = Encoding.UTF8.GetBytes("<NFe>Sample Content</NFe>");
            var fileName = "nota.xml";

            // 1. Store temporary
            var tempKey = await _storageService.StoreTemporaryAsync(tenantId, content, fileName, CancellationToken.None);
            tempKey.Should().StartWith("temp/");
            tempKey.Should().Contain(tenantId.ToString());

            // 2. Download temporary
            var downloadedTemp = await _storageService.DownloadAsync(tenantId, tempKey, CancellationToken.None);
            downloadedTemp.Should().BeEquivalentTo(content);

            // 3. Promote to final
            var finalKey = await _storageService.PromoteToFinalAsync(tenantId, tempKey, CancellationToken.None);
            finalKey.Should().StartWith("final/");
            finalKey.Should().Contain(tenantId.ToString());

            // 4. Download final
            var downloadedFinal = await _storageService.DownloadAsync(tenantId, finalKey, CancellationToken.None);
            downloadedFinal.Should().BeEquivalentTo(content);

            // 5. Delete final
            await _storageService.DeleteAsync(tenantId, finalKey, CancellationToken.None);

            // 6. Downloading deleted should throw FileNotFoundException
            Func<Task> actDownload = async () => await _storageService.DownloadAsync(tenantId, finalKey, CancellationToken.None);
            await actDownload.Should().ThrowAsync<FileNotFoundException>();
        }

        [Fact]
        public async Task StorageService_WithDirectoryTraversalAttempt_ThrowsExceptionOrResolvesSafely()
        {
            var tenantId = Guid.NewGuid();
            var maliciousFileName = "../../../etc/passwd";
            var content = Encoding.UTF8.GetBytes("malicious");

            // Normalize or sanitize file name inside implementation prevents folder traversal.
            // Our LocalNfeStorageService replaces '/' with '_' inside Path.Combine block to resolve safely:
            // "temp/{tenantId}/{Guid.NewGuid()}_{fileName}" where slashes/dots are replaced.
            var key = await _storageService.StoreTemporaryAsync(tenantId, content, maliciousFileName, CancellationToken.None);
            
            key.Should().NotContain("../");
            key.Should().NotContain("etc");
        }
    }
}
