using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Application.Services.Admin;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers.AdminSaas;

[ApiController]
[InternalAdminAuthorize("admin.observability.view")]
[Route("admin-saas/observability")]
public sealed class AdminObservabilityController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly SystemHealthService _healthService;

    public AdminObservabilityController(
        AppDbContext dbContext,
        SystemHealthService healthService)
    {
        _dbContext = dbContext;
        _healthService = healthService;
    }

    [HttpGet("health")]
    [InternalAdminAuthorize("admin.observability.view")]
    public async Task<IActionResult> GetHealth(CancellationToken cancellationToken)
    {
        try
        {
            var report = await _healthService.GetSystemHealthAsync(cancellationToken);
            return Ok(report);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("score")]
    [InternalAdminAuthorize("admin.observability.view")]
    public async Task<IActionResult> GetScore(CancellationToken cancellationToken)
    {
        try
        {
            var snapshot = await _healthService.ComputeAndSaveScoreSnapshotAsync(cancellationToken);
            return Ok(snapshot);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("errors")]
    [InternalAdminAuthorize("admin.observability.view")]
    public async Task<IActionResult> GetErrors(CancellationToken cancellationToken)
    {
        try
        {
            var errors = await _dbContext.SystemErrorEvents
                .OrderByDescending(e => e.CreatedAt)
                .Take(50)
                .ToListAsync(cancellationToken);
            return Ok(errors);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("feature-flags")]
    [InternalAdminAuthorize("admin.observability.view")]
    public async Task<IActionResult> ToggleFeatureFlag(
        [FromBody] ToggleFeatureFlagRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrEmpty(request.Key))
        {
            return BadRequest(new { message = "Chave da Feature Flag é obrigatória." });
        }

        try
        {
            var flag = await _dbContext.SystemFeatureFlags
                .FirstOrDefaultAsync(f => f.Key == request.Key, cancellationToken);

            var oldValue = "false";

            if (flag == null)
            {
                flag = new SystemFeatureFlag
                {
                    Id = Guid.NewGuid(),
                    Key = request.Key,
                    IsEnabled = request.IsEnabled,
                    Description = request.Description ?? "Feature Flag criada pelo painel de controle.",
                    RolloutStrategy = "all"
                };
                _dbContext.SystemFeatureFlags.Add(flag);
            }
            else
            {
                oldValue = flag.IsEnabled.ToString().ToLower();
                flag.IsEnabled = request.IsEnabled;
            }

            // Registrar log de auditoria
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString();
            var auditLog = new FeatureFlagAuditLog
            {
                Id = Guid.NewGuid(),
                FeatureFlagKey = request.Key,
                ChangedBy = "admin-operator",
                OldValue = oldValue,
                NewValue = request.IsEnabled.ToString().ToLower(),
                Reason = request.Reason ?? "Alteração via painel operacional.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0",
                CorrelationId = correlationId,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.FeatureFlagAuditLogs.Add(auditLog);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Ok(new { message = "Feature flag alterada com sucesso.", flag, audit = auditLog });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("/metrics")]
    public async Task<IActionResult> GetPrometheusMetrics()
    {
        // Validar token técnico
        if (!Request.Headers.TryGetValue("X-Prometheus-Token", out var token) || token != "PROMETHEUS_ENTERPRISE_KEY_2026")
        {
            return Unauthorized("Acesso negado. Requer token técnico de infraestrutura.");
        }

        // Mapear métricas simulando formato texto Prometheus
        var tenantsCount = await _dbContext.Tenants.CountAsync();
        var invoicesCount = await _dbContext.SubscriptionInvoices.CountAsync();
        var backupsCount = await _dbContext.BackupHistories.CountAsync();
        var errorsCount = await _dbContext.SystemErrorEvents.CountAsync();

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# HELP tenants_total Total de tenants cadastrados no SaaS");
        sb.AppendLine("# TYPE tenants_total gauge");
        sb.AppendLine($"tenants_total {tenantsCount}");
        sb.AppendLine();
        sb.AppendLine("# HELP invoices_total Total de faturas de faturamento emitidas");
        sb.AppendLine("# TYPE invoices_total counter");
        sb.AppendLine($"invoices_total {invoicesCount}");
        sb.AppendLine();
        sb.AppendLine("# HELP backups_total Total de backups operacionais registrados");
        sb.AppendLine("# TYPE backups_total counter");
        sb.AppendLine($"backups_total {backupsCount}");
        sb.AppendLine();
        sb.AppendLine("# HELP system_errors_total Total de incidentes capturados no Error Center");
        sb.AppendLine("# TYPE system_errors_total counter");
        sb.AppendLine($"system_errors_total {errorsCount}");

        return Content(sb.ToString(), "text/plain; version=0.0.4; charset=utf-8");
    }
}

public class ToggleFeatureFlagRequest
{
    public string Key { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public string? Description { get; set; }
    public string? Reason { get; set; }
}
