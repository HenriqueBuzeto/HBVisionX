using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.Admin;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers.AdminSaas;

[ApiController]
[Route("admin-saas/migrations")]
public sealed class AdminMigrationsController : ControllerBase
{
    private readonly AdminMigrationService _migrationService;
    private readonly SupervisorApprovalService _supervisorService;

    public AdminMigrationsController(
        AdminMigrationService migrationService,
        SupervisorApprovalService supervisorService)
    {
        _migrationService = migrationService;
        _supervisorService = supervisorService;
    }

    [HttpGet("projects")]
    [InternalAdminAuthorize("admin.migrations.view")]
    public async Task<IActionResult> ListProjects(
        [FromServices] AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var list = await dbContext.MigrationProjects
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
        return Ok(list);
    }

    [HttpGet("database-tables")]
    [InternalAdminAuthorize("admin.migrations.view")]
    public async Task<IActionResult> GetDatabaseTables(
        [FromServices] AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var tables = new List<string>();
        var conn = dbContext.Database.GetDbConnection();
        var wasOpen = conn.State == System.Data.ConnectionState.Open;
        if (!wasOpen) await conn.OpenAsync(cancellationToken);
        
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE' ORDER BY table_name;";
            using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    tables.Add(reader.GetString(0));
                }
            }
        }
        
        if (!wasOpen) await conn.CloseAsync();
        return Ok(tables);
    }

    [HttpGet("target-schema")]
    [InternalAdminAuthorize("admin.migrations.view")]
    public async Task<IActionResult> GetTargetSchema(
        [FromServices] TargetSchemaIntrospectionService introspectionService,
        CancellationToken cancellationToken)
    {
        try
        {
            var schema = await introspectionService.IntrospectSchemaAsync(cancellationToken);
            return Ok(schema);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("project/{id:guid}")]
    [InternalAdminAuthorize("admin.migrations.view")]
    public async Task<IActionResult> GetProject(
        Guid id,
        [FromServices] AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var project = await dbContext.MigrationProjects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (project == null) return NotFound(new { message = "Projeto não encontrado." });

        var mappings = await dbContext.MigrationTableMappings
            .AsNoTracking()
            .Where(m => m.MigrationJobId == id)
            .ToListAsync(cancellationToken);

        var quarantine = await dbContext.MigrationQuarantineRecords
            .AsNoTracking()
            .Where(q => q.MigrationJobId == id)
            .CountAsync(cancellationToken);

        return Ok(new { project, mappings, quarantineCount = quarantine });
    }

    [HttpPost("project")]
    [InternalAdminAuthorize("admin.migrations.view")]
    public async Task<IActionResult> CreateProject(
        [FromBody] CreateProjectRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrEmpty(request.Title))
        {
            return BadRequest(new { message = "Título do projeto é obrigatório." });
        }

        try
        {
            var project = await _migrationService.CreateProjectAsync(
                request.Title,
                request.LegacySystemName,
                request.TenantId,
                Guid.NewGuid(),
                cancellationToken
            );
            return Ok(project);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("project/{id:guid}/analyze")]
    [InternalAdminAuthorize("admin.migrations.map_tables")]
    public async Task<IActionResult> AnalyzeSchema(
        Guid id,
        [FromBody] AnalyzeSchemaRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || request.LegacyTables == null || request.LegacyTables.Count == 0)
        {
            return BadRequest(new { message = "Defina ao menos uma tabela legada para análise." });
        }

        try
        {
            var suggestions = await _migrationService.AnalyzeSchemaAndSuggestMappingsAsync(id, request.LegacyTables, cancellationToken);
            return Ok(suggestions);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("project/{id:guid}/dry-run")]
    [InternalAdminAuthorize("admin.migrations.map_tables")]
    public async Task<IActionResult> ExecuteDryRun(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var report = await _migrationService.ExecuteDryRunAsync(id, cancellationToken);
            return Ok(report);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("project/{id:guid}/sandbox")]
    [InternalAdminAuthorize("admin.migrations.map_tables")]
    public async Task<IActionResult> ExecuteSandbox(
        Guid id,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _migrationService.ExecuteSandboxMigrationAsync(id, cancellationToken);
            if (result)
            {
                return Ok(new { message = "Migração simulada na Sandbox com sucesso." });
            }
            return BadRequest(new { message = "Falha ao rodar simulação na Sandbox." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("project/{id:guid}/run")]
    [InternalAdminAuthorize("admin.migrations.map_tables")]
    public async Task<IActionResult> RunProduction(
        Guid id,
        [FromBody] RunProductionMigrationRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || request.TypedConfirmation != "CONFIRMAR")
        {
            return BadRequest(new { message = "Para migração definitiva de produção, digite 'CONFIRMAR'." });
        }

        var challenge = await ChallengeSupervisorAsync(request, "RunProductionMigration", $"Execução produtiva do projeto de migração ID {id}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        try
        {
            var success = await _migrationService.ExecuteProductionMigrationAsync(
                projectId: id,
                typedConfirmation: request.TypedConfirmation,
                supervisorId: challenge.SupervisorUserId!.Value,
                cancellationToken: cancellationToken
            );

            if (success)
            {
                return Ok(new { message = "Migração produtiva concluída e rollback point registrado." });
            }
            return BadRequest(new { message = "Falha ao executar migração produtiva." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("project/{id:guid}/rollback")]
    [InternalAdminAuthorize("admin.migrations.map_tables")]
    public async Task<IActionResult> Rollback(
        Guid id,
        [FromBody] SupervisorCriticalActionRequest request,
        CancellationToken cancellationToken)
    {
        var challenge = await ChallengeSupervisorAsync(request, "RollbackMigration", $"Executar rollback completo da migração ID {id}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        try
        {
            var success = await _migrationService.RollbackMigrationAsync(id, cancellationToken);
            if (success)
            {
                return Ok(new { message = "Rollback executado com sucesso e restaurado ponto anterior." });
            }
            return BadRequest(new { message = "Falha no processo de rollback." });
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

public class CreateProjectRequest
{
    public string Title { get; set; } = string.Empty;
    public string LegacySystemName { get; set; } = string.Empty;
    public Guid TenantId { get; set; }
}

public class AnalyzeSchemaRequest
{
    public List<string> LegacyTables { get; set; } = new();
}

public class RunProductionMigrationRequest : SupervisorCriticalActionRequest
{
    public string TypedConfirmation { get; set; } = string.Empty;
}
