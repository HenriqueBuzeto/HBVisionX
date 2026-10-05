using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/admin/permissions")]
[Route("api/admin/permissions")]
[Route("admin/permissions")]
public sealed class AdminPermissionsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AdminPermissionsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [RequirePermission(Permissions.Admin.PermissionsView)]
    public async Task<IActionResult> List(
        [FromQuery] string? q,
        [FromQuery] string? module,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 200,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Permissions
            .AsNoTracking()
            .Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(p =>
                p.Code.ToLower().Contains(search) ||
                p.DisplayName.ToLower().Contains(search) ||
                (p.Description != null && p.Description.ToLower().Contains(search)) ||
                (p.Module != null && p.Module.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(module))
        {
            query = query.Where(p => p.Module == module);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Module)
            .ThenBy(p => p.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.Id,
                p.Code,
                p.DisplayName,
                p.Description,
                p.Module,
                p.Resource,
                p.Action,
                p.RiskLevel,
                p.SupportsScope,
                p.SupportsPolicy,
                p.PolicyKey,
                p.Dependencies,
                p.SortOrder
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total
        });
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Admin.PermissionsView)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var permission = await _dbContext.Permissions
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (permission == null)
        {
            return NotFound(new { message = "Permissão não encontrada." });
        }

        return Ok(new { data = permission });
    }
}

