using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public interface INfeStorageService
    {
        Task<string> StoreTemporaryAsync(Guid tenantId, byte[] content, string fileName, CancellationToken cancellationToken);
        Task<string> PromoteToFinalAsync(Guid tenantId, string temporaryKey, CancellationToken cancellationToken);
        Task<byte[]> DownloadAsync(Guid tenantId, string key, CancellationToken cancellationToken);
        Task DeleteAsync(Guid tenantId, string key, CancellationToken cancellationToken);
    }
}
