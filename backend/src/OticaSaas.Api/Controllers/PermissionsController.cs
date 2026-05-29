// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Controller mantido para compatibilidade mas endpoint /permissions/my está desativado.
// Futuramente refazer RBAC do zero com nova arquitetura.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Api.Services;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("permissions")]
public sealed class PermissionsController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IPermissionService _permissionService;

    public PermissionsController(AppDbContext dbContext, IPermissionService permissionService)
    {
        _dbContext = dbContext;
        _permissionService = permissionService;
    }

    // LEGACY_RBAC - Endpoint desativado
    /*
    [HttpGet("my")]
    public async Task<ActionResult<object>> GetMyPermissions(CancellationToken cancellationToken)
    {
        var userId = User.FindFirst("sub")?.Value
                    ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var tenantId = User.FindFirst("tenant_id")?.Value;

        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(tenantId))
        {
            return Unauthorized(new { message = "User not authenticated" });
        }

        var userPermissions = await _permissionService.GetUserPermissionsAsync(
            Guid.Parse(userId),
            Guid.Parse(tenantId));

        var permissionCodes = userPermissions
            .Where(p => p.Value)
            .Select(p => p.Key)
            .ToList();

        return Ok(new
        {
            data = new
            {
                permissions = permissionCodes
            }
        });
    }
    */
}
