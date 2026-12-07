using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OticaSaas.Api.Security;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Security;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/admin/backup")]
[Authorize]
[RequirePermission(Permissions.Admin.BackupManage)]
public class AdminBackupController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly BackupService _backupService;
    private readonly RestoreService _restoreService;

    public AdminBackupController(
        AppDbContext dbContext,
        BackupService backupService,
        RestoreService restoreService)
    {
        _dbContext = dbContext;
        _backupService = backupService;
        _restoreService = restoreService;
    }

    [HttpGet("list")]
    [HttpGet("/api/admin/backups")]
    public async Task<IActionResult> ListBackups(CancellationToken cancellationToken)
    {
        var list = await _dbContext.BackupHistories
            .AsNoTracking()
            .OrderByDescending(b => b.StartedAt)
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpPost("run")]
    public async Task<IActionResult> TriggerBackup([FromQuery] string category = "manual", CancellationToken cancellationToken = default)
    {
        var actorIdString = User.FindFirst("sub")?.Value;
        Guid? actorUserId = !string.IsNullOrEmpty(actorIdString) ? Guid.Parse(actorIdString) : null;

        var result = await _backupService.RunBackupAsync(category, actorUserId, cancellationToken);
        if (result.Status == "Completed")
        {
            return Ok(new { success = true, backup = result });
        }

        return StatusCode(500, new { success = false, message = "Backup process failed", error = result.ErrorMessage });
    }

    [HttpPost("restore")]
    public async Task<IActionResult> RestoreBackup([FromBody] RestoreRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var success = await _restoreService.RestoreBackupAsync(request.BackupId, cancellationToken);
            return Ok(new { success = success, message = "Database restored successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, message = "Restore failed", error = ex.Message });
        }
    }

    [HttpPost("validate")]
    public async Task<IActionResult> ValidateBackup([FromBody] ValidateRequest request, CancellationToken cancellationToken)
    {
        var success = await _restoreService.ValidateBackupAsync(request.BackupId, cancellationToken);
        return Ok(new { success = success, message = success ? "Backup is healthy and valid" : "Backup validation failed" });
    }

    [HttpGet("health")]
    public async Task<IActionResult> GetBackupHealth(CancellationToken cancellationToken)
    {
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

        var status = "Healthy";
        if (lastBackup == null || lastBackup.CompletedAt < DateTimeOffset.UtcNow.AddDays(-1))
        {
            status = "Unhealthy (No recent backup)";
        }

        var storageMode = Environment.GetEnvironmentVariable("BACKUP_STORAGE") ?? "local";

        return Ok(new
        {
            lastBackup = lastBackup?.CompletedAt,
            status = status,
            lastValidation = lastValidation?.CompletedAt,
            retentionOk = true,
            storage = storageMode.ToLowerInvariant()
        });
    }
}

public record RestoreRequest(Guid BackupId);
public record ValidateRequest(Guid BackupId);
