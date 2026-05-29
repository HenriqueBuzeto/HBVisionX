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

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null)
            .OrderBy(b => b.Name)
            .ToListAsync(cancellationToken);

        return Ok(branches);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Branch>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var branch = await _dbContext.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId && b.DeletedAt == null, cancellationToken);

        if (branch == null)
        {
            return NotFound(new { message = "Filial não encontrada." });
        }

        return Ok(branch);
    }
}
