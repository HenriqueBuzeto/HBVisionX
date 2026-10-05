using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize]
public sealed class SystemHealthController : ControllerBase
{
    private static readonly DateTimeOffset StartTime = DateTimeOffset.UtcNow;
    private readonly AppDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;

    public SystemHealthController(AppDbContext dbContext, IWebHostEnvironment environment)
    {
        _dbContext = dbContext;
        _environment = environment;
    }

    [HttpGet("system-health")]
    public async Task<IActionResult> GetSystemHealth(CancellationToken cancellationToken)
    {
        // Enforce RBAC: Require 'administrador' role (meaning they have 'admin.observability.read')
        var role = User.FindFirst("role")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        if (role != "administrador")
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Acesso negado. Requer permissão admin.observability.read." });
        }

        // Measure database connection and latency
        var dbStatus = "Healthy";
        long latencyMs = 0;
        try
        {
            var sw = Stopwatch.StartNew();
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            sw.Stop();
            latencyMs = sw.ElapsedMilliseconds;

            if (!canConnect)
            {
                dbStatus = "Unhealthy";
            }
        }
        catch
        {
            dbStatus = "Unhealthy";
        }

        // Query backup history health
        var lastBackup = await _dbContext.BackupHistories
            .AsNoTracking()
            .Where(b => b.Status == "Completed")
            .OrderByDescending(b => b.CompletedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var lastValidation = await _dbContext.BackupHistories
            .AsNoTracking()
            .Where(b => b.Status == "Validated" || b.Status == "Completed")
            .OrderByDescending(b => b.CompletedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var backupStatus = "Healthy";
        if (lastBackup == null || lastBackup.CompletedAt < DateTimeOffset.UtcNow.AddDays(-1))
        {
            backupStatus = "Unhealthy (No recent backup)";
        }

        var storageMode = Environment.GetEnvironmentVariable("BACKUP_STORAGE") ?? "local";
        var nextBackupTime = DateTime.UtcNow.Date.AddDays(DateTime.UtcNow.Hour >= 2 ? 1 : 0).AddHours(2);

        var process = Process.GetCurrentProcess();
        var uptimeSeconds = (long)(DateTimeOffset.UtcNow - StartTime).TotalSeconds;

        var payload = new
        {
            status = dbStatus == "Healthy" ? "Healthy" : "Degraded",
            timestamp = DateTimeOffset.UtcNow,
            api = new
            {
                status = "Healthy",
                uptimeSeconds,
                environment = _environment.EnvironmentName
            },
            database = new
            {
                status = dbStatus,
                latencyMs,
                provider = "Npgsql"
            },
            system = new
            {
                memoryUsageMb = process.WorkingSet64 / 1024 / 1024,
                threadCount = process.Threads.Count,
                processId = process.Id
            },
            integrations = new
            {
                fiscalProvider = new
                {
                    status = "NotConfigured"
                }
            },
            backup = new
            {
                status = backupStatus,
                lastBackup = lastBackup?.CompletedAt,
                lastValidation = lastValidation?.CompletedAt,
                nextBackup = nextBackupTime,
                storage = storageMode.ToLowerInvariant()
            }
        };

        return Ok(payload);
    }

    [HttpGet("slow-test-dev")]
    [AllowAnonymous]
    public async Task<IActionResult> SlowTestDev(CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }
        await Task.Delay(1600, cancellationToken);
        return Ok(new { message = "Slow test completed" });
    }

    [HttpGet("error-test-dev")]
    [AllowAnonymous]
    public IActionResult ErrorTestDev()
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }
        throw new InvalidOperationException("Unexpected test error for Sentry verification.");
    }

    [HttpGet("validation-error-test-dev")]
    [AllowAnonymous]
    public IActionResult ValidationErrorTestDev()
    {
        if (!_environment.IsDevelopment())
        {
            return NotFound();
        }
        throw new OticaSaas.Api.Exceptions.ValidationException("Validation test error.", new Dictionary<string, string[]>
        {
            { "TestField", new[] { "Validation test error." } }
        });
    }
}
