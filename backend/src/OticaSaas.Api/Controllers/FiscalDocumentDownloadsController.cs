using System;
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
[Route("fiscal/documents/{documentId:guid}/download")]
public sealed class FiscalDocumentDownloadsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalDocumentDownloadsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("xml")]
    [RequirePermission(Permissions.Fiscal.XmlDownload)]
    public async Task<IActionResult> DownloadXml(Guid documentId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var document = await _dbContext.FiscalDocuments
            .Include(fd => fd.Branch)
            .Include(fd => fd.Files)
            .FirstOrDefaultAsync(fd => fd.Id == documentId && fd.TenantId == tenantId && fd.DeletedAt == null, cancellationToken);

        if (document == null)
        {
            return NotFound(new { message = "Documento fiscal não encontrado." });
        }

        var xmlFile = document.Files.FirstOrDefault(f => f.FileType == "xml_authorized" || f.FileType == "xml");
        if (xmlFile == null && string.IsNullOrWhiteSpace(document.XmlContent))
        {
            return NotFound(new { message = "Arquivo XML não encontrado para este documento fiscal." });
        }

        byte[] xmlBytes;
        if (xmlFile != null && !string.IsNullOrWhiteSpace(xmlFile.ContentBase64))
        {
            xmlBytes = Convert.FromBase64String(xmlFile.ContentBase64);
        }
        else
        {
            var content = document.XmlContent ?? $"<NFe><Id>{document.Id}</Id></NFe>";
            xmlBytes = Encoding.UTF8.GetBytes(content);
        }

        var fileName = $"NFe_{document.AccessKey ?? document.Id.ToString("N")}.xml";
        return File(xmlBytes, "application/xml", fileName);
    }

    [HttpGet("pdf")]
    [RequirePermission(Permissions.Fiscal.DocumentsView)]
    public async Task<IActionResult> DownloadPdf(Guid documentId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var document = await _dbContext.FiscalDocuments
            .Include(fd => fd.Branch)
            .Include(fd => fd.Files)
            .FirstOrDefaultAsync(fd => fd.Id == documentId && fd.TenantId == tenantId && fd.DeletedAt == null, cancellationToken);

        if (document == null)
        {
            return NotFound(new { message = "Documento fiscal não encontrado." });
        }

        var pdfFile = document.Files.FirstOrDefault(f => f.FileType == "danfe_pdf" || f.FileType == "pdf");
        if (pdfFile == null && document.DanfeContent == null)
        {
            return NotFound(new { message = "Arquivo DANFE PDF não encontrado para este documento fiscal." });
        }

        byte[] pdfBytes;
        if (pdfFile != null && !string.IsNullOrWhiteSpace(pdfFile.ContentBase64))
        {
            pdfBytes = Convert.FromBase64String(pdfFile.ContentBase64);
        }
        else if (document.DanfeContent != null)
        {
            pdfBytes = document.DanfeContent;
        }
        else
        {
            pdfBytes = Encoding.UTF8.GetBytes($"DANFE NFC-e - Chave {document.AccessKey}");
        }

        var fileName = $"DANFE_{document.AccessKey ?? document.Id.ToString("N")}.pdf";
        return File(pdfBytes, "application/pdf", fileName);
    }
}
