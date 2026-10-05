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

namespace OticaSaas.Infrastructure.Security;

public class BackupService
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BackupService> _logger;
    private readonly IDatabaseBackupProvider _dbProvider;
    private readonly IBackupStorageProvider _storageProvider;

    public BackupService(
        IConfiguration configuration,
        IServiceProvider serviceProvider,
        ILogger<BackupService> logger,
        IDatabaseBackupProvider dbProvider,
        IBackupStorageProvider storageProvider)
    {
        _configuration = configuration;
        _serviceProvider = serviceProvider;
        _logger = logger;
        _dbProvider = dbProvider;
        _storageProvider = storageProvider;
    }

    public async Task<BackupHistory> RunBackupAsync(string retentionCategory, Guid? actorUserId, CancellationToken cancellationToken)
    {
        var correlationId = Guid.NewGuid().ToString();
        var startTime = DateTimeOffset.UtcNow;
        _logger.LogInformation("[Backup] Starting backup process. CorrelationId: {CorrelationId}, Category: {Category}", correlationId, retentionCategory);

        var tempRawFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.dump");
        var tempEncFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.enc");

        var dbContext = _serviceProvider.GetRequiredService<AppDbContext>();

        var history = new BackupHistory
        {
            Id = Guid.NewGuid(),
            FileName = $"backup_{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.enc",
            BackupType = "full",
            RetentionCategory = retentionCategory,
            StartedAt = startTime,
            Status = "Running",
            CreatedBy = actorUserId
        };

        dbContext.BackupHistories.Add(history);
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            // 1. Resolve Providers
            var dbProvider = _dbProvider;
            var storageProvider = _storageProvider;

            history.StorageProvider = storageProvider.ProviderName;

            // 2. Run pg_dump
            _logger.LogInformation("[Backup] Executing pg_dump using {Provider}", dbProvider.GetType().Name);
            await dbProvider.BackupAsync(tempRawFile, cancellationToken);

            // 3. Encrypt AES-256
            _logger.LogInformation("[Backup] Encrypting dump file with AES-256...");
            var key = GetBackupKey();
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.GenerateIV();

                using (var rawStream = new FileStream(tempRawFile, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var encStream = new FileStream(tempEncFile, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    // Write IV first
                    await encStream.WriteAsync(aes.IV, 0, aes.IV.Length, cancellationToken);

                    using (var encryptor = aes.CreateEncryptor())
                    using (var cryptoStream = new CryptoStream(encStream, encryptor, CryptoStreamMode.Write))
                    {
                        await rawStream.CopyToAsync(cryptoStream, cancellationToken);
                    }
                }
            }
            history.Encrypted = true;

            // 4. Calculate SHA-256 of encrypted file
            _logger.LogInformation("[Backup] Calculating SHA-256 checksum...");
            using (var sha = SHA256.Create())
            using (var encStream = new FileStream(tempEncFile, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var hashBytes = await sha.ComputeHashAsync(encStream, cancellationToken);
                history.Sha256Checksum = Convert.ToHexString(hashBytes).ToLowerInvariant();
            }

            // 5. Upload
            _logger.LogInformation("[Backup] Uploading file to storage {Storage}...", storageProvider.ProviderName);
            history.SizeBytes = new FileInfo(tempEncFile).Length;

            using (var encStream = new FileStream(tempEncFile, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                await storageProvider.UploadAsync(history.FileName, encStream, cancellationToken);
            }

            // 6. Complete
            var endTime = DateTimeOffset.UtcNow;
            history.CompletedAt = endTime;
            history.DurationMs = (long)(endTime - startTime).TotalMilliseconds;
            history.Status = "Completed";

            dbContext.Entry(history).State = Microsoft.EntityFrameworkCore.EntityState.Modified;
            await dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("[Backup] Backup completed successfully. FileName: {FileName}, Size: {Size} bytes, Checksum: {Checksum}", 
                history.FileName, history.SizeBytes, history.Sha256Checksum);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Backup] Backup failed. CorrelationId: {CorrelationId}", correlationId);
            history.CompletedAt = DateTimeOffset.UtcNow;
            history.Status = "Failed";
            history.ErrorMessage = ex.Message;

            dbContext.Entry(history).State = Microsoft.EntityFrameworkCore.EntityState.Modified;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            if (File.Exists(tempRawFile)) File.Delete(tempRawFile);
            if (File.Exists(tempEncFile)) File.Delete(tempEncFile);
        }

        return history;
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
