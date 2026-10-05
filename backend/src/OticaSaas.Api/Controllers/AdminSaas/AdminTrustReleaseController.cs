using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.Admin;

namespace OticaSaas.Api.Controllers.AdminSaas;

[ApiController]
[Route("admin-saas/trust-releases")]
public sealed class AdminTrustReleaseController : ControllerBase
{
    private readonly AdminTrustReleaseService _trustReleaseService;
    private readonly SupervisorApprovalService _supervisorService;

    public AdminTrustReleaseController(
        AdminTrustReleaseService trustReleaseService,
        SupervisorApprovalService supervisorService)
    {
        _trustReleaseService = trustReleaseService;
        _supervisorService = supervisorService;
    }

    [HttpGet]
    [InternalAdminAuthorize("admin.finance.view")]
    public async Task<IActionResult> ListTrustReleases(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _trustReleaseService.ListTrustReleasesAsync(page, pageSize, tenantId, cancellationToken);
        return Ok(result);
    }

    [HttpPost]
    [InternalAdminAuthorize("admin.finance.trust_release")]
    public async Task<IActionResult> GrantTrustRelease(
        [FromBody] GrantTrustReleaseRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || request.Days <= 0)
        {
            return BadRequest(new { message = "Prazo de liberação inválido." });
        }

        var challenge = await ChallengeSupervisorAsync(request, "GrantTrustRelease", $"Ativação do Modo Confiança por {request.Days} dias para o tenant ID {request.TenantId}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        try
        {
            await _trustReleaseService.GrantTrustReleaseAsync(
                tenantId: request.TenantId,
                days: request.Days,
                reason: request.Reason,
                adminUserId: challenge.SupervisorUserId!.Value,
                cancellationToken: cancellationToken
            );

            return Ok(new { message = "Modo Confiança ativado com sucesso." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/revoke")]
    [InternalAdminAuthorize("admin.finance.trust_release")]
    public async Task<IActionResult> RevokeTrustRelease(
        Guid id,
        [FromBody] SupervisorCriticalActionRequest request,
        CancellationToken cancellationToken)
    {
        var challenge = await ChallengeSupervisorAsync(request, "RevokeTrustRelease", $"Revogação antecipada do Modo Confiança ID {id}", cancellationToken);
        if (!challenge.Success) return Unauthorized(new { message = challenge.ErrorMessage });

        try
        {
            await _trustReleaseService.RevokeTrustReleaseAsync(id, request.Reason, challenge.SupervisorUserId!.Value, cancellationToken);
            return Ok(new { message = "Liberação em Modo Confiança revogada com sucesso." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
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

public sealed class GrantTrustReleaseRequest : SupervisorCriticalActionRequest
{
    public Guid TenantId { get; set; }
    public int Days { get; set; }
}
