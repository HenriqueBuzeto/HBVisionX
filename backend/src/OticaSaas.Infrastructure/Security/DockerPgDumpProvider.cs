using Microsoft.Extensions.Configuration;
using Npgsql;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Common;

namespace OticaSaas.Infrastructure.Security;

public class DockerPgDumpProvider : IDatabaseBackupProvider
{
    private readonly IConfiguration _configuration;

    public DockerPgDumpProvider(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task BackupAsync(string targetFilePath, CancellationToken cancellationToken)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var containerName = Environment.GetEnvironmentVariable("POSTGRES_CONTAINER_NAME") ?? "otica_postgres";

        var startInfo = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = $"exec -i -e PGPASSWORD={builder.Password} {containerName} pg_dump -U {builder.Username} -d {builder.Database} -F c",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        using (var fileStream = new FileStream(targetFilePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true))
        {
            await process.StandardOutput.BaseStream.CopyToAsync(fileStream, linkedCts.Token);
        }

        var errorTask = process.StandardError.ReadToEndAsync(linkedCts.Token);
        try
        {
            await process.WaitForExitAsync(linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
            throw new TimeoutException("docker pg_dump process timed out after 30 seconds.");
        }

        if (process.ExitCode != 0)
        {
            var error = await errorTask;
            throw new InvalidOperationException($"docker pg_dump failed with exit code {process.ExitCode}. Error: {error}");
        }
    }

    public async Task RestoreAsync(string sourceFilePath, CancellationToken cancellationToken)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var containerName = Environment.GetEnvironmentVariable("POSTGRES_CONTAINER_NAME") ?? "otica_postgres";

        var startInfo = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = $"exec -i -e PGPASSWORD={builder.Password} {containerName} pg_restore -U {builder.Username} -d {builder.Database} --clean --if-exists -F c",
            RedirectStandardInput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        using (var fileStream = new FileStream(sourceFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            await fileStream.CopyToAsync(process.StandardInput.BaseStream, linkedCts.Token);
        }
        process.StandardInput.Close();

        var errorTask = process.StandardError.ReadToEndAsync(linkedCts.Token);
        try
        {
            await process.WaitForExitAsync(linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
            throw new TimeoutException("docker pg_restore process timed out after 30 seconds.");
        }

        if (process.ExitCode > 1)
        {
            var error = await errorTask;
            throw new InvalidOperationException($"docker pg_restore failed with exit code {process.ExitCode}. Error: {error}");
        }
    }

    public async Task RestoreTablesAsync(string sourceFilePath, System.Collections.Generic.IEnumerable<string> tables, CancellationToken cancellationToken)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var containerName = Environment.GetEnvironmentVariable("POSTGRES_CONTAINER_NAME") ?? "otica_postgres";

        var tableArgs = string.Join(" ", System.Linq.Enumerable.Select(tables, t => $"-t \"{t}\""));

        var startInfo = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = $"exec -i -e PGPASSWORD={builder.Password} {containerName} pg_restore -U {builder.Username} -d {builder.Database} --clean --if-exists {tableArgs} -F c",
            RedirectStandardInput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        using (var fileStream = new FileStream(sourceFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            await fileStream.CopyToAsync(process.StandardInput.BaseStream, linkedCts.Token);
        }
        process.StandardInput.Close();

        var errorTask = process.StandardError.ReadToEndAsync(linkedCts.Token);
        try
        {
            await process.WaitForExitAsync(linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
            throw new TimeoutException("docker pg_restore tables process timed out after 30 seconds.");
        }

        if (process.ExitCode > 1)
        {
            var error = await errorTask;
            throw new InvalidOperationException($"docker pg_restore tables failed with exit code {process.ExitCode}. Error: {error}");
        }
    }

    public async Task RestoreToCustomDbAsync(string sourceFilePath, string targetDbName, CancellationToken cancellationToken)
    {
        // Sanitize database name to prevent command injection
        if (System.Text.RegularExpressions.Regex.IsMatch(targetDbName, @"[^a-zA-Z0-9_]"))
        {
            throw new ArgumentException("Invalid database name for restore sandbox.", nameof(targetDbName));
        }

        var connectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var containerName = Environment.GetEnvironmentVariable("POSTGRES_CONTAINER_NAME") ?? "otica_postgres";

        var startInfo = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = $"exec -i -e PGPASSWORD={builder.Password} {containerName} pg_restore -U {builder.Username} -d {targetDbName} --clean --if-exists -F c",
            RedirectStandardInput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        using (var fileStream = new FileStream(sourceFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            await fileStream.CopyToAsync(process.StandardInput.BaseStream, linkedCts.Token);
        }
        process.StandardInput.Close();

        var errorTask = process.StandardError.ReadToEndAsync(linkedCts.Token);
        try
        {
            await process.WaitForExitAsync(linkedCts.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
            throw new TimeoutException("docker pg_restore to custom db process timed out after 30 seconds.");
        }

        if (process.ExitCode > 1)
        {
            var error = await errorTask;
            throw new InvalidOperationException($"docker pg_restore to custom db failed with exit code {process.ExitCode}. Error: {error}");
        }
    }
}
