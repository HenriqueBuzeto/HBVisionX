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
[Route("fiscal/documents/{documentId:guid}/download")]
public sealed class FiscalDocumentDownloadsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalDocumentDownloadsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("xml")]
    public async Task<ActionResult> DownloadXml(Guid documentId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var document = await _dbContext.FiscalDocuments
            .Include(fd => fd.Branch)
            .Include(fd => fd.Files)
            .FirstOrDefaultAsync(fd => fd.Id == documentId && fd.Branch.TenantId == tenantId, cancellationToken);

        if (document == null)
        {
            return NotFound(new { message = "Documento fiscal não encontrado." });
        }

        var xmlFile = document.Files.FirstOrDefault(f => f.FileType == "xml");
        if (xmlFile == null)
        {
            return NotFound(new { message = "Arquivo XML não encontrado." });
        }

        // TODO: Implementar download do arquivo do storage
        return Ok(new { success = true, fileUrl = xmlFile.StorageKey });
    }

    [HttpGet("pdf")]
    public async Task<ActionResult> DownloadPdf(Guid documentId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var document = await _dbContext.FiscalDocuments
            .Include(fd => fd.Branch)
            .Include(fd => fd.Files)
            .FirstOrDefaultAsync(fd => fd.Id == documentId && fd.Branch.TenantId == tenantId, cancellationToken);

        if (document == null)
        {
            return NotFound(new { message = "Documento fiscal não encontrado." });
        }

        var pdfFile = document.Files.FirstOrDefault(f => f.FileType == "pdf");
        if (pdfFile == null)
        {
            return NotFound(new { message = "Arquivo PDF não encontrado." });
        }

        // TODO: Implementar download do arquivo do storage
        return Ok(new { success = true, fileUrl = pdfFile.StorageKey });
    }
}
