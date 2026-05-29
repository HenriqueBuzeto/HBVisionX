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
[Route("fiscal/series")]
public sealed class FiscalSeriesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalSeriesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<FiscalSeries>>> List(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var series = await _dbContext.FiscalSeries
            .AsNoTracking()
            .Include(fs => fs.Branch)
            .Where(fs => fs.Branch.TenantId == tenantId)
            .OrderBy(fs => fs.Model)
            .ThenBy(fs => fs.Series)
            .ToListAsync(cancellationToken);

        return Ok(series);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FiscalSeries>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var fiscalSeries = await _dbContext.FiscalSeries
            .AsNoTracking()
            .Include(fs => fs.Branch)
            .FirstOrDefaultAsync(fs => fs.Id == id && fs.Branch.TenantId == tenantId, cancellationToken);

        if (fiscalSeries == null)
        {
            return NotFound(new { message = "Série fiscal não encontrada." });
        }

        return Ok(fiscalSeries);
    }

    [HttpPost]
    public async Task<ActionResult<FiscalSeries>> Create([FromBody] CreateFiscalSeriesRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var fiscalSeries = new FiscalSeries
        {
            BranchId = request.BranchId,
            Model = request.Model,
            Series = request.Series,
            NextNumber = request.NextNumber,
            Environment = request.Environment,
            Status = request.Status,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.FiscalSeries.Add(fiscalSeries);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = fiscalSeries.Id }, fiscalSeries);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<FiscalSeries>> Update(Guid id, [FromBody] UpdateFiscalSeriesRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var fiscalSeries = await _dbContext.FiscalSeries
            .Include(fs => fs.Branch)
            .FirstOrDefaultAsync(fs => fs.Id == id && fs.Branch.TenantId == tenantId, cancellationToken);

        if (fiscalSeries == null)
        {
            return NotFound(new { message = "Série fiscal não encontrada." });
        }

        fiscalSeries.NextNumber = request.NextNumber;
        fiscalSeries.Environment = request.Environment;
        fiscalSeries.Status = request.Status;
        fiscalSeries.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(fiscalSeries);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var fiscalSeries = await _dbContext.FiscalSeries
            .Include(fs => fs.Branch)
            .FirstOrDefaultAsync(fs => fs.Id == id && fs.Branch.TenantId == tenantId, cancellationToken);

        if (fiscalSeries == null)
        {
            return NotFound(new { message = "Série fiscal não encontrada." });
        }

        _dbContext.FiscalSeries.Remove(fiscalSeries);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }
}

public record CreateFiscalSeriesRequest(Guid BranchId, string Model, int Series, int NextNumber = 1, string Environment = "homologation", string Status = "active");
public record UpdateFiscalSeriesRequest(int NextNumber, string Environment, string Status);
