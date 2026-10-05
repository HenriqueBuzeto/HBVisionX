using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Domain.Common;

public interface IBackupStorageProvider
{
    string ProviderName { get; }
    Task UploadAsync(string fileName, Stream contentStream, CancellationToken cancellationToken);
    Task<Stream> DownloadAsync(string fileName, CancellationToken cancellationToken);
    Task DeleteAsync(string fileName, CancellationToken cancellationToken);
    Task<IEnumerable<string>> ListAsync(CancellationToken cancellationToken);
}
