using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace OticaSaas.Infrastructure.Security;

public class RestoreService
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RestoreService> _logger;
    private readonly IDatabaseBackupProvider _dbProvider;
    private readonly IBackupStorageProvider _storageProvider;

    public RestoreService(
        IConfiguration configuration,
        IServiceProvider serviceProvider,
        ILogger<RestoreService> logger,
        IDatabaseBackupProvider dbProvider,
        IBackupStorageProvider storageProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
        _logger = logger;
        _dbProvider = dbProvider;
        _storageProvider = storageProvider;
    }

    public async Task<bool> RestoreBackupAsync(Guid backupId, CancellationToken cancellationToken)
    {
        var correlationId = Guid.NewGuid().ToString();
        _logger.LogInformation("[Restore] Starting restore process for Backup ID: {BackupId}, CorrelationId: {CorrelationId}", backupId, correlationId);

        var dbContext = _serviceProvider.GetRequiredService<AppDbContext>();
        var history = await dbContext.BackupHistories.FirstOrDefaultAsync(b => b.Id == backupId, cancellationToken);
        if (history == null)
        {
            throw new InvalidOperationException($"Backup with ID {backupId} not found in database history.");
        }

        var tempEncFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.enc");
        var tempRawFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.dump");

        try
        {
            // 1. Resolve Providers
            var dbProvider = _dbProvider;
            var storageProvider = _storageProvider;

            // 2. Download from storage
            _logger.LogInformation("[Restore] Downloading backup file {FileName} from {Storage}...", history.FileName, storageProvider.ProviderName);
            using (var downloadStream = await storageProvider.DownloadAsync(history.FileName, cancellationToken))
            using (var fileStream = new FileStream(tempEncFile, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await downloadStream.CopyToAsync(fileStream, cancellationToken);
            }

            // 3. Verify SHA-256 Checksum
            _logger.LogInformation("[Restore] Verifying SHA-256 checksum...");
            string calculatedHash;
            using (var sha = SHA256.Create())
            using (var encStream = new FileStream(tempEncFile, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var hashBytes = await sha.ComputeHashAsync(encStream, cancellationToken);
                calculatedHash = Convert.ToHexString(hashBytes).ToLowerInvariant();
            }

            if (calculatedHash != history.Sha256Checksum)
            {
                throw new InvalidOperationException($"Checksum verification failed! Expected: {history.Sha256Checksum}, Calculated: {calculatedHash}");
            }
            _logger.LogInformation("[Restore] Checksum verified successfully.");

            // 4. Decrypt AES-256
            _logger.LogInformation("[Restore] Decrypting backup file...");
            var key = GetBackupKey();
            using (var aes = Aes.Create())
            {
                aes.Key = key;

                using (var encStream = new FileStream(tempEncFile, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] iv = new byte[16];
                    int bytesRead = await encStream.ReadAsync(iv, 0, 16, cancellationToken);
                    if (bytesRead < 16)
                    {
                        throw new InvalidOperationException("Failed to read initialization vector (IV) from backup file.");
                    }
                    aes.IV = iv;

                    using (var decryptor = aes.CreateDecryptor())
                    using (var cryptoStream = new CryptoStream(encStream, decryptor, CryptoStreamMode.Read))
                    using (var rawStream = new FileStream(tempRawFile, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await cryptoStream.CopyToAsync(rawStream, cancellationToken);
                    }
                }
            }

            // 5. Restore via pg_restore
            _logger.LogInformation("[Restore] Executing pg_restore using {Provider}...", dbProvider.GetType().Name);
            await dbProvider.RestoreAsync(tempRawFile, cancellationToken);

            history.Status = "Restored";
            await dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("[Restore] Database restored successfully for Backup ID: {BackupId}", backupId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Restore] Restore failed for Backup ID: {BackupId}", backupId);
            throw;
        }
        finally
        {
            if (File.Exists(tempEncFile)) File.Delete(tempEncFile);
            if (File.Exists(tempRawFile)) File.Delete(tempRawFile);
        }
    }

    public async Task<bool> ValidateBackupAsync(Guid backupId, CancellationToken cancellationToken)
    {
        var correlationId = Guid.NewGuid().ToString();
        _logger.LogInformation("[Restore] Starting backup validation for Backup ID: {BackupId}, CorrelationId: {CorrelationId}", backupId, correlationId);

        var dbContext = _serviceProvider.GetRequiredService<AppDbContext>();
        var history = await dbContext.BackupHistories.FirstOrDefaultAsync(b => b.Id == backupId, cancellationToken);
        if (history == null)
        {
            throw new InvalidOperationException($"Backup with ID {backupId} not found in database history.");
        }

        var tempEncFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.enc");
        var tempRawFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.dump");

        try
        {
            var storageProvider = _storageProvider;

            // Download
            using (var downloadStream = await storageProvider.DownloadAsync(history.FileName, cancellationToken))
            using (var fileStream = new FileStream(tempEncFile, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await downloadStream.CopyToAsync(fileStream, cancellationToken);
            }

            // Checksum
            string calculatedHash;
            using (var sha = SHA256.Create())
            using (var encStream = new FileStream(tempEncFile, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var hashBytes = await sha.ComputeHashAsync(encStream, cancellationToken);
                calculatedHash = Convert.ToHexString(hashBytes).ToLowerInvariant();
            }

            if (calculatedHash != history.Sha256Checksum)
            {
                return false;
            }

            // Decrypt
            var key = GetBackupKey();
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                using (var encStream = new FileStream(tempEncFile, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] iv = new byte[16];
                    int bytesRead = await encStream.ReadAsync(iv, 0, 16, cancellationToken);
                    if (bytesRead < 16) return false;
                    aes.IV = iv;

                    using (var decryptor = aes.CreateDecryptor())
                    using (var cryptoStream = new CryptoStream(encStream, decryptor, CryptoStreamMode.Read))
                    using (var rawStream = new FileStream(tempRawFile, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await cryptoStream.CopyToAsync(rawStream, cancellationToken);
                    }
                }
            }

            history.Status = "Validated";
            await dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("[Restore] Backup validation succeeded for Backup ID: {BackupId}", backupId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Restore] Backup validation failed for Backup ID: {BackupId}", backupId);
            return false;
        }
        finally
        {
            if (File.Exists(tempEncFile)) File.Delete(tempEncFile);
            if (File.Exists(tempRawFile)) File.Delete(tempRawFile);
        }
    }

    private byte[] GetBackupKey()
    {
        var keyStr = Environment.GetEnvironmentVariable("BACKUP_ENCRYPTION_KEY") 
            ?? _configuration["Backup:EncryptionKey"] 
            ?? "DEFAULT_BACKUP_ENC_KEY_32CHARS_MINIMUM_REQUIRED";
        
        using var sha256 = SHA256.Create();
        return sha256.ComputeHash(Encoding.UTF8.GetBytes(keyStr));
    }
}
