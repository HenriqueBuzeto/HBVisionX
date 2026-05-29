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
[Route("fiscal/files")]
public sealed class FiscalFilesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalFilesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<FiscalFile>>> List(
        [FromQuery] Guid? documentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = _dbContext.FiscalFiles
            .AsNoTracking()
            .Include(ff => ff.FiscalDocument)
            .ThenInclude(fd => fd.Branch)
            .Where(ff => ff.FiscalDocument.Branch.TenantId == tenantId);

        if (documentId.HasValue)
        {
            query = query.Where(ff => ff.FiscalDocumentId == documentId.Value);
        }

        var files = await query
            .OrderByDescending(ff => ff.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(files);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FiscalFile>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var file = await _dbContext.FiscalFiles
            .AsNoTracking()
            .Include(ff => ff.FiscalDocument)
            .ThenInclude(fd => fd.Branch)
            .FirstOrDefaultAsync(ff => ff.Id == id && ff.FiscalDocument.Branch.TenantId == tenantId, cancellationToken);

        if (file == null)
        {
            return NotFound(new { message = "Arquivo fiscal não encontrado." });
        }

        return Ok(file);
    }
}
