using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Common;

namespace OticaSaas.Infrastructure.Security;

public class LocalFileStorageProvider : IBackupStorageProvider
{
    private readonly string _storagePath;

    public string ProviderName => "local";

    public LocalFileStorageProvider()
    {
        _storagePath = System.Environment.GetEnvironmentVariable("LOCAL_BACKUP_PATH") 
            ?? Path.Combine(System.AppContext.BaseDirectory, "backups");

        if (!Directory.Exists(_storagePath))
        {
            Directory.CreateDirectory(_storagePath);
        }
    }

    public async Task UploadAsync(string fileName, Stream contentStream, CancellationToken cancellationToken)
    {
        var targetPath = Path.Combine(_storagePath, fileName);
        using var fileStream = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true);
        await contentStream.CopyToAsync(fileStream, cancellationToken);
    }

    public Task<Stream> DownloadAsync(string fileName, CancellationToken cancellationToken)
    {
        var targetPath = Path.Combine(_storagePath, fileName);
        if (!File.Exists(targetPath))
        {
            throw new FileNotFoundException($"Backup file {fileName} not found locally.");
        }
        Stream stream = new FileStream(targetPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string fileName, CancellationToken cancellationToken)
    {
        var targetPath = Path.Combine(_storagePath, fileName);
        if (File.Exists(targetPath))
        {
            File.Delete(targetPath);
        }
        return Task.CompletedTask;
    }

    public Task<IEnumerable<string>> ListAsync(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(_storagePath))
        {
            return Task.FromResult(Enumerable.Empty<string>());
        }

        var files = Directory.GetFiles(_storagePath)
            .Select(Path.GetFileName)
            .Where(f => !string.IsNullOrEmpty(f))
            .Select(f => f!)
            .AsEnumerable();

        return Task.FromResult(files);
    }
}
