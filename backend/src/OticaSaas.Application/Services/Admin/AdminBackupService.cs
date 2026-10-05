using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Security;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Services.Admin;

public class AdminBackupService
{
    private readonly AppDbContext _dbContext;
    private readonly BackupService _backupService;
    private readonly IDatabaseBackupProvider _dbProvider;
    private readonly IBackupStorageProvider _storageProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminBackupService> _logger;

    public AdminBackupService(
        AppDbContext dbContext,
        BackupService backupService,
        IDatabaseBackupProvider dbProvider,
        IBackupStorageProvider storageProvider,
        IConfiguration configuration,
        ILogger<AdminBackupService> logger)
    {
        _dbContext = dbContext;
        _backupService = backupService;
        _dbProvider = dbProvider;
        _storageProvider = storageProvider;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<List<BackupHistory>> GetBackupsAsync(
        string? status, 
        string? category, 
        int page = 1, 
        int pageSize = 10, 
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.BackupHistories.AsQueryable();

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(x => x.Status == status);
        }

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(x => x.RetentionCategory == category);
        }

        return await query
            .OrderByDescending(x => x.StartedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<BackupHistory> RunManualBackupAsync(
        string category, 
        bool isProtected, 
        Guid? actorUserId, 
        CancellationToken cancellationToken = default)
    {
        var key = Environment.GetEnvironmentVariable("BACKUP_ENCRYPTION_KEY")
                  ?? _configuration["Backup:EncryptionKey"];

        if (string.IsNullOrEmpty(key))
        {
            throw new InvalidOperationException("Chave de criptografia 'BACKUP_ENCRYPTION_KEY' não está definida.");
        }

        var history = await _backupService.RunBackupAsync(category, actorUserId, cancellationToken);
        
        if (history.Status == "Completed" && isProtected)
        {
            history.IsProtected = true;
            history.Status = "Protected";
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return history;
    }

    public async Task<bool> ValidateSandboxAsync(Guid backupId, CancellationToken cancellationToken)
    {
        var correlationId = Guid.NewGuid().ToString();
        var history = await _dbContext.BackupHistories.FirstOrDefaultAsync(b => b.Id == backupId, cancellationToken);
        if (history == null)
        {
            throw new KeyNotFoundException($"Backup com ID {backupId} não encontrado.");
        }

        var key = Environment.GetEnvironmentVariable("BACKUP_ENCRYPTION_KEY")
                  ?? _configuration["Backup:EncryptionKey"];

        if (string.IsNullOrEmpty(key))
        {
            history.Status = "ValidationFailed";
            history.ErrorMessage = "Chave de criptografia 'BACKUP_ENCRYPTION_KEY' não está definida.";
            await _dbContext.SaveChangesAsync(cancellationToken);
            throw new InvalidOperationException("Chave de criptografia 'BACKUP_ENCRYPTION_KEY' não está definida.");
        }

        _logger.LogInformation("[BackupAdmin] Iniciando validação sandbox. BackupId: {BackupId}, CorrelationId: {CorrelationId}", backupId, correlationId);
        history.Status = "Validating";
        await _dbContext.SaveChangesAsync(cancellationToken);

        var tempEncFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.enc");
        var tempRawFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.dump");
        var sandboxDbName = $"backup_sandbox_{Guid.NewGuid():N}";

        try
        {
            // 1. Download
            using (var downloadStream = await _storageProvider.DownloadAsync(history.FileName, cancellationToken))
            using (var fileStream = new FileStream(tempEncFile, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await downloadStream.CopyToAsync(fileStream, cancellationToken);
            }

            // 2. Checksum antes da descriptografia
            string calculatedHash;
            using (var sha = SHA256.Create())
            using (var encStream = new FileStream(tempEncFile, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var hashBytes = await sha.ComputeHashAsync(encStream, cancellationToken);
                calculatedHash = Convert.ToHexString(hashBytes).ToLowerInvariant();
            }

            if (calculatedHash != history.Sha256Checksum)
            {
                throw new InvalidOperationException($"Checksum inválido! Esperado: {history.Sha256Checksum}, Calculado: {calculatedHash}");
            }

            // 3. Descriptografar
            var keyBytes = GetEncryptionKeyBytes(key);
            using (var aes = Aes.Create())
            {
                aes.Key = keyBytes;
                using (var encStream = new FileStream(tempEncFile, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] iv = new byte[16];
                    int bytesRead = await encStream.ReadAsync(iv, 0, 16, cancellationToken);
                    if (bytesRead < 16) throw new InvalidOperationException("Falha ao ler IV do arquivo de backup.");
                    aes.IV = iv;

                    using (var decryptor = aes.CreateDecryptor())
                    using (var cryptoStream = new CryptoStream(encStream, decryptor, CryptoStreamMode.Read))
                    using (var rawStream = new FileStream(tempRawFile, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await cryptoStream.CopyToAsync(rawStream, cancellationToken);
                    }
                }
            }

            // 4. Criar Sandbox DB no PostgreSQL
            await ExecuteRawAdminSqlAsync("postgres", $"CREATE DATABASE {sandboxDbName};");

            // 5. Restore para Sandbox
            await _dbProvider.RestoreToCustomDbAsync(tempRawFile, sandboxDbName, cancellationToken);

            // 6. Testes de sanidade na sandbox
            var tenantsCount = await ExecuteScalarAsync<long>(sandboxDbName, "SELECT COUNT(*) FROM tenants;");
            _logger.LogInformation("[BackupAdmin] Validação Sandbox concluída. Tenants encontrados: {Count}", tenantsCount);

            history.Status = "Validated";
            history.ErrorMessage = null;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[BackupAdmin] Falha ao validar backup na sandbox. BackupId: {BackupId}", backupId);
            history.Status = "ValidationFailed";
            history.ErrorMessage = ex.Message;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return false;
        }
        finally
        {
            // Limpeza física
            if (File.Exists(tempEncFile)) File.Delete(tempEncFile);
            if (File.Exists(tempRawFile)) File.Delete(tempRawFile);

            // DROP DATABASE na sandbox garantido com WITH (FORCE)
            try
            {
                await ExecuteRawAdminSqlAsync("postgres", $"DROP DATABASE IF EXISTS {sandboxDbName} WITH (FORCE);");
            }
            catch (Exception dropEx)
            {
                _logger.LogWarning(dropEx, "[BackupAdmin] Erro ao limpar sandbox database {DbName}", sandboxDbName);
            }
        }
    }

    public async Task<bool> RunFullRestoreAsync(
        Guid backupId, 
        string typedTenantNameConfirmation, 
        string reason, 
        Guid supervisorId, 
        CancellationToken cancellationToken = default)
    {
        var correlationId = Guid.NewGuid().ToString();
        var history = await _dbContext.BackupHistories.FirstOrDefaultAsync(b => b.Id == backupId, cancellationToken);
        if (history == null)
        {
            throw new KeyNotFoundException($"Backup com ID {backupId} não encontrado.");
        }

        if (history.Status != "Validated")
        {
            throw new InvalidOperationException("Não é permitido restaurar um backup que não passou com sucesso pela validação em Sandbox.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("O motivo do restore é obrigatório.");
        }

        // Simula verificação do nome do Tenant para confirmação
        if (typedTenantNameConfirmation != "CONFIRMAR")
        {
            throw new ArgumentException("Confirmação inválida. Digite 'CONFIRMAR' para prosseguir.");
        }

        var key = Environment.GetEnvironmentVariable("BACKUP_ENCRYPTION_KEY")
                  ?? _configuration["Backup:EncryptionKey"];

        if (string.IsNullOrEmpty(key))
        {
            throw new InvalidOperationException("Chave de criptografia 'BACKUP_ENCRYPTION_KEY' não está definida.");
        }

        _logger.LogInformation("[BackupAdmin] Iniciando restore completo. BackupId: {BackupId}, CorrelationId: {CorrelationId}, Motivo: {Reason}", backupId, correlationId, reason);
        history.Status = "Restoring";
        await _dbContext.SaveChangesAsync(cancellationToken);

        var tempEncFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.enc");
        var tempRawFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.dump");

        try
        {
            // 1. Rollback Point: Gera backup automático do estado atual
            _logger.LogInformation("[BackupAdmin] Gerando backup automático de rollback...");
            var rollbackBackup = await _backupService.RunBackupAsync("manual", supervisorId, cancellationToken);
            rollbackBackup.IsProtected = true;
            rollbackBackup.Status = "Protected";
            await _dbContext.SaveChangesAsync(cancellationToken);

            // 2. Download e decodificação do backup alvo
            using (var downloadStream = await _storageProvider.DownloadAsync(history.FileName, cancellationToken))
            using (var fileStream = new FileStream(tempEncFile, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await downloadStream.CopyToAsync(fileStream, cancellationToken);
            }

            var keyBytes = GetEncryptionKeyBytes(key);
            using (var aes = Aes.Create())
            {
                aes.Key = keyBytes;
                using (var encStream = new FileStream(tempEncFile, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] iv = new byte[16];
                    int bytesRead = await encStream.ReadAsync(iv, 0, 16, cancellationToken);
                    if (bytesRead < 16) throw new InvalidOperationException("Falha ao ler IV do backup.");
                    aes.IV = iv;

                    using (var decryptor = aes.CreateDecryptor())
                    using (var cryptoStream = new CryptoStream(encStream, decryptor, CryptoStreamMode.Read))
                    using (var rawStream = new FileStream(tempRawFile, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await cryptoStream.CopyToAsync(rawStream, cancellationToken);
                    }
                }
            }

            // 3. Restore real
            await _dbProvider.RestoreAsync(tempRawFile, cancellationToken);

            history.Status = "Restored";
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[BackupAdmin] Falha ao executar restore real. BackupId: {BackupId}", backupId);
            history.Status = "RestoreFailed";
            history.ErrorMessage = ex.Message;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return false;
        }
        finally
        {
            if (File.Exists(tempEncFile)) File.Delete(tempEncFile);
            if (File.Exists(tempRawFile)) File.Delete(tempRawFile);
        }
    }

    public async Task<bool> RunPartialRestoreAsync(
        Guid backupId, 
        List<string> tables, 
        Guid supervisorId, 
        CancellationToken cancellationToken = default)
    {
        var correlationId = Guid.NewGuid().ToString();
        var history = await _dbContext.BackupHistories.FirstOrDefaultAsync(b => b.Id == backupId, cancellationToken);
        if (history == null)
        {
            throw new KeyNotFoundException($"Backup com ID {backupId} não encontrado.");
        }

        var criticalTables = new[] { "tenants", "users", "permissions", "tenant_financial_ledgers", "subscription_invoices", "subscription_payments", "internal_admin_audit_logs", "outbox_messages" };
        var hasCritical = tables.Any(t => criticalTables.Contains(t.ToLowerInvariant()));

        _logger.LogInformation("[BackupAdmin] Iniciando restore parcial de tabelas: {Tables}. Crítico: {IsCritical}", string.Join(", ", tables), hasCritical);

        var key = Environment.GetEnvironmentVariable("BACKUP_ENCRYPTION_KEY")
                  ?? _configuration["Backup:EncryptionKey"];

        if (string.IsNullOrEmpty(key))
        {
            throw new InvalidOperationException("Chave de criptografia 'BACKUP_ENCRYPTION_KEY' não está definida.");
        }

        var tempEncFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.enc");
        var tempRawFile = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.dump");

        try
        {
            // Download e decodificação
            using (var downloadStream = await _storageProvider.DownloadAsync(history.FileName, cancellationToken))
            using (var fileStream = new FileStream(tempEncFile, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await downloadStream.CopyToAsync(fileStream, cancellationToken);
            }

            var keyBytes = GetEncryptionKeyBytes(key);
            using (var aes = Aes.Create())
            {
                aes.Key = keyBytes;
                using (var encStream = new FileStream(tempEncFile, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] iv = new byte[16];
                    int bytesRead = await encStream.ReadAsync(iv, 0, 16, cancellationToken);
                    if (bytesRead < 16) throw new InvalidOperationException("Falha ao ler IV.");
                    aes.IV = iv;

                    using (var decryptor = aes.CreateDecryptor())
                    using (var cryptoStream = new CryptoStream(encStream, decryptor, CryptoStreamMode.Read))
                    using (var rawStream = new FileStream(tempRawFile, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await cryptoStream.CopyToAsync(rawStream, cancellationToken);
                    }
                }
            }

            await _dbProvider.RestoreTablesAsync(tempRawFile, tables, cancellationToken);
            return true;
        }
        finally
        {
            if (File.Exists(tempEncFile)) File.Delete(tempEncFile);
            if (File.Exists(tempRawFile)) File.Delete(tempRawFile);
        }
    }

    public async Task<int> RunRetentionPolicyAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("[BackupAdmin] Iniciando execução da política de retenção...");
        var backups = await _dbContext.BackupHistories
            .Where(b => b.Status != "RetentionDeleted")
            .ToListAsync(cancellationToken);

        int deletedCount = 0;
        foreach (var b in backups)
        {
            if (b.IsProtected || b.RetentionCategory == "manual")
            {
                continue;
            }

            // Exemplo de política de retenção simplificada:
            // Daily > 7 dias ➔ Deleta
            var age = DateTimeOffset.UtcNow - b.StartedAt;
            bool shouldDelete = false;

            if (b.RetentionCategory == "daily" && age.TotalDays > 7) shouldDelete = true;
            else if (b.RetentionCategory == "weekly" && age.TotalDays > 28) shouldDelete = true;
            else if (b.RetentionCategory == "monthly" && age.TotalDays > 365) shouldDelete = true;

            if (shouldDelete)
            {
                // Verifica se é o último backup restante
                var otherBackupsCount = backups.Count(x => x.Id != b.Id && x.Status == "Completed");
                if (otherBackupsCount == 0)
                {
                    _logger.LogWarning("[BackupAdmin] Impedindo exclusão do backup {Id} pois é o único backup restante do sistema.", b.Id);
                    continue;
                }

                _logger.LogInformation("[BackupAdmin] Removendo arquivo físico e marcando backup {Id} como RetentionDeleted.", b.Id);
                await _storageProvider.DeleteAsync(b.FileName, cancellationToken);

                b.Status = "RetentionDeleted";
                deletedCount++;
            }
        }

        if (deletedCount > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return deletedCount;
    }

    private byte[] GetEncryptionKeyBytes(string keyStr)
    {
        using var sha256 = SHA256.Create();
        return sha256.ComputeHash(Encoding.UTF8.GetBytes(keyStr));
    }

    private async Task ExecuteRawAdminSqlAsync(string dbName, string sql)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = dbName
        };

        using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private async Task<T> ExecuteScalarAsync<T>(string dbName, string sql)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = dbName
        };

        using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();

        using var command = new NpgsqlCommand(sql, connection);
        var result = await command.ExecuteScalarAsync();
        return (T)Convert.ChangeType(result, typeof(T))!;
    }
}
