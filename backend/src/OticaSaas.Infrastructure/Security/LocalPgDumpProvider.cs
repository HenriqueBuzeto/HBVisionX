using Microsoft.Extensions.Configuration;
using Npgsql;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Domain.Common;

namespace OticaSaas.Infrastructure.Security;

public class LocalPgDumpProvider : IDatabaseBackupProvider
{
    private readonly IConfiguration _configuration;

    public LocalPgDumpProvider(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task BackupAsync(string targetFilePath, CancellationToken cancellationToken)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        
        var pgDumpPath = Environment.GetEnvironmentVariable("PG_DUMP_PATH") ?? "pg_dump";

        var startInfo = new ProcessStartInfo
        {
            FileName = pgDumpPath,
            Arguments = $"--host={builder.Host} --port={builder.Port} --username={builder.Username} --dbname={builder.Database} --format=custom --file=\"{targetFilePath}\"",
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        startInfo.EnvironmentVariables["PGPASSWORD"] = builder.Password;

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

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
            throw new TimeoutException("pg_dump process timed out after 30 seconds.");
        }

        if (process.ExitCode != 0)
        {
            var error = await errorTask;
            throw new InvalidOperationException($"pg_dump failed with exit code {process.ExitCode}. Error: {error}");
        }
    }

    public async Task RestoreAsync(string sourceFilePath, CancellationToken cancellationToken)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        
        var pgRestorePath = Environment.GetEnvironmentVariable("PG_RESTORE_PATH") ?? "pg_restore";

        var startInfo = new ProcessStartInfo
        {
            FileName = pgRestorePath,
            Arguments = $"--host={builder.Host} --port={builder.Port} --username={builder.Username} --dbname={builder.Database} --clean --if-exists --format=custom \"{sourceFilePath}\"",
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        startInfo.EnvironmentVariables["PGPASSWORD"] = builder.Password;

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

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
            throw new TimeoutException("pg_restore process timed out after 30 seconds.");
        }

        if (process.ExitCode > 1)
        {
            var error = await errorTask;
            throw new InvalidOperationException($"pg_restore failed with exit code {process.ExitCode}. Error: {error}");
        }
    }

    public async Task RestoreTablesAsync(string sourceFilePath, System.Collections.Generic.IEnumerable<string> tables, CancellationToken cancellationToken)
    {
        var connectionString = _configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var pgRestorePath = Environment.GetEnvironmentVariable("PG_RESTORE_PATH") ?? "pg_restore";

        var tableArgs = string.Join(" ", System.Linq.Enumerable.Select(tables, t => $"-t \"{t}\""));

        var startInfo = new ProcessStartInfo
        {
            FileName = pgRestorePath,
            Arguments = $"--host={builder.Host} --port={builder.Port} --username={builder.Username} --dbname={builder.Database} --clean --if-exists {tableArgs} --format=custom \"{sourceFilePath}\"",
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        startInfo.EnvironmentVariables["PGPASSWORD"] = builder.Password;

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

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
            throw new TimeoutException("pg_restore tables process timed out after 30 seconds.");
        }

        if (process.ExitCode > 1)
        {
            var error = await errorTask;
            throw new InvalidOperationException($"pg_restore tables failed with exit code {process.ExitCode}. Error: {error}");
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
        var pgRestorePath = Environment.GetEnvironmentVariable("PG_RESTORE_PATH") ?? "pg_restore";

        var startInfo = new ProcessStartInfo
        {
            FileName = pgRestorePath,
            Arguments = $"--host={builder.Host} --port={builder.Port} --username={builder.Username} --dbname={targetDbName} --clean --if-exists --format=custom \"{sourceFilePath}\"",
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        startInfo.EnvironmentVariables["PGPASSWORD"] = builder.Password;

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, cts.Token);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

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
            throw new TimeoutException("pg_restore to custom db process timed out after 30 seconds.");
        }

        if (process.ExitCode > 1)
        {
            var error = await errorTask;
            throw new InvalidOperationException($"pg_restore to custom db failed with exit code {process.ExitCode}. Error: {error}");
        }
    }
}
