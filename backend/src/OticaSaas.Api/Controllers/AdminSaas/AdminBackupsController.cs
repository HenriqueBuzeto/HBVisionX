using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.Admin;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Api.Controllers.AdminSaas;

[ApiController]
[Route("admin-saas/backups")]
public sealed class AdminBackupsController : ControllerBase
{
    private readonly AdminBackupService _backupService;
    private readonly SupervisorApprovalService _supervisorService;

    public AdminBackupsController(
        AdminBackupService backupService,
        SupervisorApprovalService supervisorService)
    {
        _backupService = backupService;
        _supervisorService = supervisorService;
    }

    [HttpGet]
    [InternalAdminAuthorize("admin.backups.view")]
    public async Task<IActionResult> ListBackups(
        [FromQuery] string? status = null,
        [FromQuery] string? category = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _backupService.GetBackupsAsync(status, category, page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpPost("run")]
    [InternalAdminAuthorize("admin.backups.manage")]
    public async Task<IActionResult> RunManualBackup(
        [FromBody] RunBackupRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrEmpty(request.Category))
        {
            return BadRequest(new { message = "Categoria de retenção inválida." });
        }

        var challenge = await ChallengeSupervisorAsync(request, "RunManualBackup", $"Execução de backup manual na categoria {request.Category}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        try
        {
            var history = await _backupService.RunManualBackupAsync(
                category: request.Category,
                isProtected: request.IsProtected,
                actorUserId: challenge.SupervisorUserId,
                cancellationToken: cancellationToken
            );

            return Ok(new { message = "Backup manual concluído com sucesso.", backup = history });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/validate")]
    [InternalAdminAuthorize("admin.backups.manage")]
    public async Task<IActionResult> ValidateSandbox(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var validated = await _backupService.ValidateSandboxAsync(id, cancellationToken);
            if (validated)
            {
                return Ok(new { message = "Backup pré-validado e estruturado na Sandbox com sucesso." });
            }
            else
            {
                return BadRequest(new { message = "Validação de Sandbox falhou. Verifique os logs operacionais." });
            }
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/restore/full")]
    [InternalAdminAuthorize("admin.backups.restore")]
    public async Task<IActionResult> RestoreFull(
        Guid id,
        [FromBody] RestoreFullRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || request.TypedTenantNameConfirmation != "CONFIRMAR")
        {
            return BadRequest(new { message = "Por favor, digite 'CONFIRMAR' para autorizar a restauração completa." });
        }

        var challenge = await ChallengeSupervisorAsync(request, "RestoreFull", $"Restauração total e destrutiva do banco de dados a partir do backup ID {id}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        try
        {
            var success = await _backupService.RunFullRestoreAsync(
                backupId: id,
                typedTenantNameConfirmation: request.TypedTenantNameConfirmation,
                reason: request.Reason,
                supervisorId: challenge.SupervisorUserId!.Value,
                cancellationToken: cancellationToken
            );

            if (success)
            {
                return Ok(new { message = "Restauração total executada com sucesso." });
            }
            return BadRequest(new { message = "Restauração falhou." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/restore/partial")]
    [InternalAdminAuthorize("admin.backups.restore")]
    public async Task<IActionResult> RestorePartial(
        Guid id,
        [FromBody] RestorePartialRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || request.Tables == null || request.Tables.Count == 0)
        {
            return BadRequest(new { message = "Selecione ao menos uma tabela para restauração parcial." });
        }

        var challenge = await ChallengeSupervisorAsync(request, "RestorePartial", $"Restauração parcial de tabelas ({string.Join(", ", request.Tables)}) a partir do backup ID {id}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        try
        {
            var success = await _backupService.RunPartialRestoreAsync(
                backupId: id,
                tables: request.Tables,
                supervisorId: challenge.SupervisorUserId!.Value,
                cancellationToken: cancellationToken
            );

            if (success)
            {
                return Ok(new { message = "Restauração parcial de tabelas executada com sucesso." });
            }
            return BadRequest(new { message = "Restauração parcial falhou." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private async Task<SupervisorApprovalResult> ChallengeSupervisorAsync(
        SupervisorCriticalActionRequest request,
        string action,
        string description,
        CancellationToken cancellationToken)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        return await _supervisorService.ChallengeAsync(
            email: request.SupervisorEmail,
            password: request.SupervisorPassword,
            actionName: action,
            description: description,
            ipAddress: ipAddress,
            userAgent: userAgent,
            cancellationToken: cancellationToken
        );
    }
}

public class RunBackupRequest : SupervisorCriticalActionRequest
{
    public string Category { get; set; } = "manual";
    public bool IsProtected { get; set; }
}

public class RestoreFullRequest : SupervisorCriticalActionRequest
{
    public string TypedTenantNameConfirmation { get; set; } = string.Empty;
}

public class RestorePartialRequest : SupervisorCriticalActionRequest
{
    public List<string> Tables { get; set; } = new();
}
