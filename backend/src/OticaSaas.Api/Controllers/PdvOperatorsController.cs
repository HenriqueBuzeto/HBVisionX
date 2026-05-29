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
[Route("pdv/operators")]
public sealed class PdvOperatorsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public PdvOperatorsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<User>>> List(
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = _dbContext.Users
            .AsNoTracking()
            .Include(u => u.UserProfiles)
            .ThenInclude(up => up.Profile)
            .Where(u => u.TenantId == tenantId && u.DeletedAt == null);

        if (branchId.HasValue)
        {
            query = query.Where(u => u.PrimaryBranchId == branchId.Value);
        }

        var operators = await query
            .OrderBy(u => u.Name)
            .ToListAsync(cancellationToken);

        return Ok(operators);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<User>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var user = await _dbContext.Users
            .AsNoTracking()
            .Include(u => u.UserProfiles)
            .ThenInclude(up => up.Profile)
            .FirstOrDefaultAsync(u => u.Id == id && u.TenantId == tenantId && u.DeletedAt == null, cancellationToken);

        if (user == null)
        {
            return NotFound(new { message = "Operador não encontrado." });
        }

        return Ok(user);
    }
}
