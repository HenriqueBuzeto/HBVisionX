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
[Route("fiscal/documents")]
public sealed class FiscalDocumentsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalDocumentsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? status,
        [FromQuery] string? model,
        [FromQuery] Guid? branchId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.FiscalDocuments
            .AsNoTracking()
            .Include(fd => fd.Branch)
            .Where(fd => fd.Branch.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(fd => fd.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(model))
        {
            query = query.Where(fd => fd.Model == model);
        }

        if (branchId.HasValue)
        {
            query = query.Where(fd => fd.BranchId == branchId.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(fd => fd.CreatedAt)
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
    public async Task<ActionResult<FiscalDocument>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var document = await _dbContext.FiscalDocuments
            .AsNoTracking()
            .Include(fd => fd.Branch)
            .Include(fd => fd.Items)
            .Include(fd => fd.Events)
            .Include(fd => fd.Files)
            .FirstOrDefaultAsync(fd => fd.Id == id && fd.Branch.TenantId == tenantId, cancellationToken);

        if (document == null)
        {
            return NotFound(new { message = "Documento fiscal não encontrado." });
        }

        return Ok(document);
    }
}
