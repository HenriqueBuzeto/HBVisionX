using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Security;
using Xunit;

namespace OticaSaas.Api.Tests;

public class FakeBackupStorageProvider : IBackupStorageProvider
{
    private readonly Dictionary<string, byte[]> _storage = new();

    public string ProviderName => "fake_s3";

    public async Task UploadAsync(string fileName, Stream contentStream, CancellationToken cancellationToken)
    {
        using var ms = new MemoryStream();
        await contentStream.CopyToAsync(ms, cancellationToken);
        _storage[fileName] = ms.ToArray();
    }

    public Task<Stream> DownloadAsync(string fileName, CancellationToken cancellationToken)
    {
        if (!_storage.TryGetValue(fileName, out var data))
        {
            throw new FileNotFoundException($"File {fileName} not found in fake storage.");
        }
        Stream stream = new MemoryStream(data);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string fileName, CancellationToken cancellationToken)
    {
        _storage.Remove(fileName);
        return Task.CompletedTask;
    }

    public Task<IEnumerable<string>> ListAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(_storage.Keys.AsEnumerable());
    }

    public byte[] GetFileData(string fileName)
    {
        return _storage[fileName];
    }
}

public class BackupRestoreTests
{
    private readonly DbContextOptions<AppDbContext> _dbOptions;

    public BackupRestoreTests()
    {
        _dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"backup_test_db_{Guid.NewGuid():N}")
            .Options;
    }

    [Fact]
    public async Task Backup_And_Restore_Workflow_Should_Succeed()
    {
        // Arrange
        var cancellationToken = CancellationToken.None;
        var backupKey = "TEST_BACKUP_ENCRYPTION_KEY_32CHARS_LONG!";
        Environment.SetEnvironmentVariable("BACKUP_ENCRYPTION_KEY", backupKey);
        Environment.SetEnvironmentVariable("BACKUP_MODE", "local");
        Environment.SetEnvironmentVariable("BACKUP_STORAGE", "s3");

        var dumpContent = "DUMMY POSTGRESQL DUMP SQL DATA CONTENT";
        
        // Mock DB Backup Provider
        var mockDbBackupProvider = new Mock<IDatabaseBackupProvider>();
        mockDbBackupProvider.Setup(p => p.BackupAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<string, CancellationToken>((path, ct) =>
            {
                File.WriteAllText(path, dumpContent);
            })
            .Returns(Task.CompletedTask);

        mockDbBackupProvider.Setup(p => p.RestoreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Setup Fake Storage
        var fakeStorage = new FakeBackupStorageProvider();

        // Setup DI
        var services = new ServiceCollection();
        var mockConfig = new Mock<IConfiguration>();
        
        // Connection string mock
        mockConfig.Setup(c => c.GetSection("ConnectionStrings")["DefaultConnection"])
            .Returns("Host=localhost;Port=5432;Database=test;Username=postgres;Password=otica");

        services.AddSingleton(mockConfig.Object);
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"backup_db_{Guid.NewGuid():N}")
            .Options;
        services.AddSingleton(options);
        services.AddScoped<AppDbContext, TestAppDbContext>();

        var loggerMock = new Mock<ILogger<BackupService>>();
        services.AddSingleton(loggerMock.Object);

        var restoreLoggerMock = new Mock<ILogger<RestoreService>>();
        services.AddSingleton(restoreLoggerMock.Object);

        var serviceProvider = services.BuildServiceProvider();

        // Setup Custom Service Resolver in BackupService
        var backupService = new BackupService(
            mockConfig.Object, 
            serviceProvider, 
            loggerMock.Object, 
            mockDbBackupProvider.Object, 
            fakeStorage);

        var restoreService = new RestoreService(
            mockConfig.Object, 
            serviceProvider, 
            restoreLoggerMock.Object, 
            mockDbBackupProvider.Object, 
            fakeStorage);

        // Let's execute the backup
        var backupHistory = await backupService.RunBackupAsync("daily", Guid.NewGuid(), cancellationToken);

        // Assert Backup Succeeded
        backupHistory.Status.Should().Be("Completed");
        backupHistory.Encrypted.Should().BeTrue();
        backupHistory.Sha256Checksum.Should().NotBeNullOrEmpty();
        backupHistory.SizeBytes.Should().BeGreaterThan(0);

        // Verify the file was uploaded to our fake storage provider
        var filesList = await fakeStorage.ListAsync(cancellationToken);
        filesList.Should().Contain(backupHistory.FileName);

        // Verify file is encrypted (does not contain plaintext dumpContent)
        var fileStream = await fakeStorage.DownloadAsync(backupHistory.FileName, cancellationToken);
        using (var reader = new StreamReader(fileStream))
        {
            var content = await reader.ReadToEndAsync();
            content.Should().NotContain(dumpContent);
        }

        // Validate Backup
        var validationSuccess = await restoreService.ValidateBackupAsync(backupHistory.Id, cancellationToken);
        validationSuccess.Should().BeTrue();

        // Restore Backup
        var restoreSuccess = await restoreService.RestoreBackupAsync(backupHistory.Id, cancellationToken);
        restoreSuccess.Should().BeTrue();
    }
}
