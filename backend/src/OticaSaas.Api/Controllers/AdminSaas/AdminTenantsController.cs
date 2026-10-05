using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Application.Services.Admin;

namespace OticaSaas.Api.Controllers.AdminSaas;

[ApiController]
[Route("admin-saas/tenants")]
public sealed class AdminTenantsController : ControllerBase
{
    private readonly AdminTenantService _tenantService;

    public AdminTenantsController(AdminTenantService tenantService)
    {
        _tenantService = tenantService;
    }

    [HttpGet]
    [InternalAdminAuthorize("admin.tenants.view")]
    public async Task<IActionResult> ListTenants(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _tenantService.ListTenantsAsync(page, pageSize, search, status, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [InternalAdminAuthorize("admin.tenants.view")]
    public async Task<IActionResult> GetTenantDetails(Guid id, CancellationToken cancellationToken)
    {
        var result = await _tenantService.GetTenantDetailsAsync(id, cancellationToken);
        if (result == null)
        {
            return NotFound(new { message = "Tenant não encontrado." });
        }
        return Ok(result);
    }

    [HttpPost("{id:guid}/status")]
    [InternalAdminAuthorize("admin.tenants.manage_status")]
    public async Task<IActionResult> UpdateTenantStatus(
        Guid id,
        [FromBody] UpdateTenantStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Status) || string.IsNullOrWhiteSpace(request.Reason))
        {
            return BadRequest(new { message = "Status e justificativa (Reason) são obrigatórios." });
        }

        var allowedStatus = new List<string> { "active", "trialing", "overdue", "blocked", "suspended" };
        var requestStatusLower = request.Status.ToLowerInvariant();
        if (!allowedStatus.Contains(requestStatusLower))
        {
            return BadRequest(new { message = $"Status inválido. Escolha entre: {string.Join(", ", allowedStatus)}" });
        }

        Guid adminUserId;
        try
        {
            adminUserId = TenantUserResolver.GetUserId(User);
        }
        catch
        {
            // Fallback for elevated session / test mock if needed
            adminUserId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        }

        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "0.0.0.0";
        var userAgent = HttpContext.Request.Headers["User-Agent"].ToString() ?? "Unknown";

        try
        {
            await _tenantService.UpdateTenantStatusAsync(
                tenantId: id,
                newStatus: requestStatusLower,
                reason: request.Reason,
                adminUserId: adminUserId,
                ipAddress: ipAddress,
                userAgent: userAgent,
                cancellationToken: cancellationToken
            );

            return Ok(new { message = "Status do tenant atualizado com sucesso." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = ex.Message });
        }
    }
}

public sealed class UpdateTenantStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}
