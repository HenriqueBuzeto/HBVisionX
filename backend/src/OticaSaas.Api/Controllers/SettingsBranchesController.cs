using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("settings/branches")]
public sealed class SettingsBranchesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public SettingsBranchesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<Branch>>> List(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await new BranchAccessService(_dbContext).GetAllowedBranchIdsAsync(tenantId, TenantUserResolver.GetUserId(User), cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null && allowedBranches.Contains(b.Id))
            .OrderBy(b => b.Name)
            .ToListAsync(cancellationToken);

        return Ok(branches);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Branch>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await new BranchAccessService(_dbContext).GetAllowedBranchIdsAsync(tenantId, TenantUserResolver.GetUserId(User), cancellationToken);

        var branch = await _dbContext.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId && b.DeletedAt == null && allowedBranches.Contains(b.Id), cancellationToken);

        if (branch == null)
        {
            return NotFound(new { message = "Filial não encontrada." });
        }

        return Ok(branch);
    }
}
