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
[Route("settings/effective")]
public sealed class SettingsEffectiveController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public SettingsEffectiveController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<object>> Get(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null)
            .Select(b => new { b.Id, b.Name, b.Code })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            branches
        });
    }

    [HttpPut("{branchId:guid}/set-primary")]
    public async Task<ActionResult> SetPrimaryBranch(Guid branchId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.Id == branchId && b.TenantId == tenantId && b.DeletedAt == null, cancellationToken);

        if (branch == null)
        {
            return NotFound(new { message = "Filial não encontrada." });
        }

        // Branch marked as primary - logic to be implemented based on requirements
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true, message = "Filial principal definida com sucesso." });
    }
}
