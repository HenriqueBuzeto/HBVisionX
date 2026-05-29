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
[Route("admin/data-migrations")]
public sealed class AdminDataMigrationsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AdminDataMigrationsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.MigrationJobs
            .AsNoTracking()
            .Where(mj => mj.TargetTenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(mj => mj.Status == status);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(mj => mj.CreatedAt)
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

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MigrationJob>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var migrationJob = await _dbContext.MigrationJobs
            .AsNoTracking()
            .FirstOrDefaultAsync(mj => mj.Id == id && mj.TargetTenantId == tenantId, cancellationToken);

        if (migrationJob == null)
        {
            return NotFound(new { message = "Job de migração não encontrado." });
        }

        return Ok(migrationJob);
    }

    [HttpPost]
    public async Task<ActionResult<MigrationJob>> Create([FromBody] CreateMigrationJobRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var migrationJob = new MigrationJob
        {
            TargetTenantId = tenantId,
            TargetBranchId = request.TargetBranchId,
            CreatedByUserId = request.CreatedByUserId,
            Status = "pending",
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.MigrationJobs.Add(migrationJob);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = migrationJob.Id }, migrationJob);
    }

    [HttpPut("{id:guid}/start")]
    public async Task<ActionResult<MigrationJob>> Start(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var migrationJob = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(mj => mj.Id == id && mj.TargetTenantId == tenantId, cancellationToken);

        if (migrationJob == null)
        {
            return NotFound(new { message = "Job de migração não encontrado." });
        }

        migrationJob.Status = "running";
        migrationJob.StartedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(migrationJob);
    }

    [HttpPut("{id:guid}/complete")]
    public async Task<ActionResult<MigrationJob>> Complete(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var migrationJob = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(mj => mj.Id == id && mj.TargetTenantId == tenantId, cancellationToken);

        if (migrationJob == null)
        {
            return NotFound(new { message = "Job de migração não encontrado." });
        }

        migrationJob.Status = "completed";
        migrationJob.FinishedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(migrationJob);
    }

    [HttpPut("{id:guid}/fail")]
    public async Task<ActionResult<MigrationJob>> Fail(Guid id, [FromBody] FailMigrationJobRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var migrationJob = await _dbContext.MigrationJobs
            .FirstOrDefaultAsync(mj => mj.Id == id && mj.TargetTenantId == tenantId, cancellationToken);

        if (migrationJob == null)
        {
            return NotFound(new { message = "Job de migração não encontrado." });
        }

        migrationJob.Status = "failed";
        migrationJob.Notes = request.ErrorMessage;
        migrationJob.FinishedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(migrationJob);
    }
}

public record CreateMigrationJobRequest(Guid TargetBranchId, Guid CreatedByUserId);
public record FailMigrationJobRequest(string ErrorMessage);
