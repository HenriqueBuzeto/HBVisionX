// LEGACY_RBAC - Desativado em 26/05/2026
// Sistema desativou RBAC por permissões. Controller mantido para compatibilidade mas endpoints estão desativados.
// Futuramente refazer RBAC do zero com nova arquitetura.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

/*
[ApiController]
[Authorize]
[Route("admin/permission-changes")]
[Route("api/admin/permission-changes")]
public sealed class AdminPermissionChangesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AdminPermissionChangesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] Guid? userId,
        [FromQuery] Guid? permissionId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.UserPermissionOverrides
            .AsNoTracking()
            .Where(upo => upo.TenantId == tenantId);

        if (userId.HasValue)
        {
            query = query.Where(upo => upo.UserId == userId.Value);
        }

        if (permissionId.HasValue)
        {
            query = query.Where(upo => upo.PermissionId == permissionId.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(upo => upo.UpdatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total
        });
    }

    [HttpDelete]
    public async Task<ActionResult> Delete(
        [FromQuery] Guid userId,
        [FromQuery] Guid permissionId,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var overrideRecord = await _dbContext.UserPermissionOverrides
            .FirstOrDefaultAsync(upo => upo.TenantId == tenantId && upo.UserId == userId && upo.PermissionId == permissionId, cancellationToken);

        if (overrideRecord == null)
        {
            return NotFound(new { message = "Override de permissão não encontrado." });
        }

        _dbContext.UserPermissionOverrides.Remove(overrideRecord);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }
}
*/
