using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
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
    [RequirePermission(Permissions.Fiscal.DocumentsView)]
    public async Task<ActionResult<List<FiscalFile>>> List(
        [FromQuery] Guid? documentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = _dbContext.FiscalFiles
            .AsNoTracking()
            .Include(ff => ff.FiscalDocument)
            .ThenInclude(fd => fd.Branch)
            .Where(ff => ff.TenantId == tenantId && ff.DeletedAt == null);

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
    [RequirePermission(Permissions.Fiscal.DocumentsView)]
    public async Task<ActionResult<FiscalFile>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var file = await _dbContext.FiscalFiles
            .AsNoTracking()
            .Include(ff => ff.FiscalDocument)
            .ThenInclude(fd => fd.Branch)
            .FirstOrDefaultAsync(ff => ff.Id == id && ff.TenantId == tenantId && ff.DeletedAt == null, cancellationToken);

        if (file == null)
        {
            return NotFound(new { message = "Arquivo fiscal não encontrado." });
        }

        return Ok(file);
    }

    [HttpGet("{id:guid}/download")]
    [RequirePermission(Permissions.Fiscal.XmlDownload)]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var file = await _dbContext.FiscalFiles
            .AsNoTracking()
            .Include(ff => ff.FiscalDocument)
            .FirstOrDefaultAsync(ff => ff.Id == id && ff.TenantId == tenantId && ff.DeletedAt == null, cancellationToken);

        if (file == null)
        {
            return NotFound(new { message = "Arquivo fiscal não encontrado." });
        }

        byte[] contentBytes;
        if (!string.IsNullOrWhiteSpace(file.ContentBase64))
        {
            contentBytes = Convert.FromBase64String(file.ContentBase64);
        }
        else
        {
            var fallback = $"Arquivo fiscal {file.FileType} referente ao documento {file.FiscalDocumentId}";
            contentBytes = Encoding.UTF8.GetBytes(fallback);
        }

        var isXml = file.FileType.Contains("xml", StringComparison.OrdinalIgnoreCase);
        var contentType = isXml ? "application/xml" : "application/pdf";
        var extension = isXml ? "xml" : "pdf";
        var fileName = $"{file.FileType}_{file.FiscalDocumentId:N}.{extension}";

        return File(contentBytes, contentType, fileName);
    }
}
