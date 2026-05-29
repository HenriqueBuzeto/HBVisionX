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
[Route("admin/permissions")]
public sealed class AdminPermissionsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AdminPermissionsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<Permission>>> List(CancellationToken cancellationToken)
    {
        var permissions = await _dbContext.Permissions
            .AsNoTracking()
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Resource)
            .ThenBy(p => p.Action)
            .ToListAsync(cancellationToken);

        return Ok(permissions);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Permission>> Get(Guid id, CancellationToken cancellationToken)
    {
        var permission = await _dbContext.Permissions
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (permission == null)
        {
            return NotFound(new { message = "Permissão não encontrada." });
        }

        return Ok(permission);
    }

    [HttpPost]
    public async Task<ActionResult<Permission>> Create([FromBody] CreatePermissionRequest request, CancellationToken cancellationToken)
    {
        var permission = new Permission
        {
            Module = request.Module,
            Resource = request.Resource,
            Action = request.Action,
            Description = request.Description
        };

        _dbContext.Permissions.Add(permission);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = permission.Id }, permission);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Permission>> Update(Guid id, [FromBody] UpdatePermissionRequest request, CancellationToken cancellationToken)
    {
        var permission = await _dbContext.Permissions
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (permission == null)
        {
            return NotFound(new { message = "Permissão não encontrada." });
        }

        permission.Module = request.Module;
        permission.Resource = request.Resource;
        permission.Action = request.Action;
        permission.Description = request.Description;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(permission);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var permission = await _dbContext.Permissions
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (permission == null)
        {
            return NotFound(new { message = "Permissão não encontrada." });
        }

        _dbContext.Permissions.Remove(permission);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }
}

public record CreatePermissionRequest(string Module, string Resource, string Action, string? Description);
public record UpdatePermissionRequest(string Module, string Resource, string Action, string? Description);
*/
