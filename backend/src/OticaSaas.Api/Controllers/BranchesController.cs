using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Contracts.Branches;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("branches")]
public sealed class BranchesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public BranchesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<BranchListItemDto>>> List(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await new BranchAccessService(_dbContext).GetAllowedBranchIdsAsync(tenantId, TenantUserResolver.GetUserId(User), cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null && allowedBranches.Contains(b.Id))
            .OrderBy(b => b.Name)
            .Select(b => new BranchListItemDto
            {
                Id = b.Id,
                Name = b.Name,
                Code = b.Code
            })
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

    [HttpPost]
    [RequirePermission(Permissions.Admin.BranchesManage)]
    public async Task<ActionResult<Branch>> Create([FromBody] CreateBranchRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await new BranchAccessService(_dbContext).GetAllowedBranchIdsAsync(tenantId, TenantUserResolver.GetUserId(User), cancellationToken);

        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Code = request.Code,
            Cnpj = request.Cnpj,
            Address = request.Address,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.Branches.Add(branch);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = branch.Id }, branch);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(Permissions.Admin.BranchesManage)]
    public async Task<ActionResult<Branch>> Update(Guid id, [FromBody] UpdateBranchRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await new BranchAccessService(_dbContext).GetAllowedBranchIdsAsync(tenantId, TenantUserResolver.GetUserId(User), cancellationToken);

        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId && b.DeletedAt == null && allowedBranches.Contains(b.Id), cancellationToken);

        if (branch == null)
        {
            return NotFound(new { message = "Filial não encontrada." });
        }

        branch.Name = request.Name;
        branch.Code = request.Code;
        branch.Cnpj = request.Cnpj;
        branch.Address = request.Address;
        branch.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(branch);
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(Permissions.Admin.BranchesManage)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var allowedBranches = await new BranchAccessService(_dbContext).GetAllowedBranchIdsAsync(tenantId, TenantUserResolver.GetUserId(User), cancellationToken);

        var branch = await _dbContext.Branches
            .FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId && b.DeletedAt == null && allowedBranches.Contains(b.Id), cancellationToken);

        if (branch == null)
        {
            return NotFound(new { message = "Filial não encontrada." });
        }

        branch.DeletedAt = DateTimeOffset.UtcNow;
        branch.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }
}

public record CreateBranchRequest(string Name, string? Code, string? Cnpj, string? Address);
public record UpdateBranchRequest(string Name, string? Code, string? Cnpj, string? Address);
