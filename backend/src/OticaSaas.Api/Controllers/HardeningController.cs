using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Services.Hardening;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/internal/hardening")]
[Authorize(Roles = "administrador")] // Strictly limited to admin/internal roles
public sealed class HardeningController : ControllerBase
{
    private readonly ChaosService _chaosService;
    private readonly PilotOnboardingService _onboardingService;
    private readonly DisasterRecoveryService _drService;
    private readonly AppDbContext _dbContext;

    public HardeningController(
        ChaosService chaosService,
        PilotOnboardingService onboardingService,
        DisasterRecoveryService drService,
        AppDbContext dbContext)
    {
        _chaosService = chaosService;
        _onboardingService = onboardingService;
        _drService = drService;
        _dbContext = dbContext;
    }

    [HttpPost("chaos/trigger")]
    public async Task<IActionResult> TriggerChaos([FromBody] TriggerChaosRequest request, CancellationToken cancellationToken)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        
        try
        {
            var log = await _chaosService.TriggerChaosSimulationAsync(request.Component, environment, cancellationToken);
            return Ok(log);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("pilots/onboard")]
    public async Task<IActionResult> OnboardPilot([FromBody] OnboardPilotRequest request, CancellationToken cancellationToken)
    {
        await _onboardingService.OnboardPilotTenantAsync(request.TenantId, request.TenantName, cancellationToken);
        return Ok(new { message = "Tenant pilot successfully onboarded.", tenantId = request.TenantId });
    }

    [HttpPost("dr/restore-drill")]
    public async Task<IActionResult> RunDrill([FromBody] RestoreDrillRequest request, CancellationToken cancellationToken)
    {
        var result = await _drService.RunRestoreDrillAsync(request.BackupFile, cancellationToken);
        return Ok(result);
    }
}

public sealed class TriggerChaosRequest
{
    public string Component { get; set; } = string.Empty;
}

public sealed class OnboardPilotRequest
{
    public Guid TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
}

public sealed class RestoreDrillRequest
{
    public string BackupFile { get; set; } = string.Empty;
}
