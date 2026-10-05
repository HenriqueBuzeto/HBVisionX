using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Purchases
{
    public class LocalNfeStorageService : INfeStorageService
    {
        private readonly string _baseDir;

        public LocalNfeStorageService()
        {
            _baseDir = Path.Combine(Path.GetTempPath(), "OticaSaasNfeStorage");
            if (!Directory.Exists(_baseDir))
            {
                Directory.CreateDirectory(_baseDir);
            }
        }

        public Task<string> StoreTemporaryAsync(Guid tenantId, byte[] content, string fileName, CancellationToken cancellationToken)
        {
            var cleanFileName = Path.GetFileName(fileName);
            var key = $"temp/{tenantId}/{Guid.NewGuid()}_{cleanFileName}";
            var fullPath = Path.Combine(_baseDir, key.Replace("/", "_"));
            
            var dir = Path.GetDirectoryName(fullPath);
            if (dir != null && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(fullPath, content);
            return Task.FromResult(key);
        }

        public Task<string> PromoteToFinalAsync(Guid tenantId, string temporaryKey, CancellationToken cancellationToken)
        {
            var tempPath = Path.Combine(_baseDir, temporaryKey.Replace("/", "_"));
            if (!File.Exists(tempPath))
            {
                throw new FileNotFoundException("Arquivo temporário não encontrado no storage.", temporaryKey);
            }

            var finalKey = temporaryKey.Replace("temp/", "final/");
            var finalPath = Path.Combine(_baseDir, finalKey.Replace("/", "_"));

            var dir = Path.GetDirectoryName(finalPath);
            if (dir != null && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.Move(tempPath, finalPath);
            return Task.FromResult(finalKey);
        }

        public Task<byte[]> DownloadAsync(Guid tenantId, string key, CancellationToken cancellationToken)
        {
            var fullPath = Path.Combine(_baseDir, key.Replace("/", "_"));
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException("Documento não encontrado no storage.", key);
            }

            return Task.FromResult(File.ReadAllBytes(fullPath));
        }

        public Task DeleteAsync(Guid tenantId, string key, CancellationToken cancellationToken)
        {
            var fullPath = Path.Combine(_baseDir, key.Replace("/", "_"));
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
            return Task.CompletedTask;
        }
    }
}
