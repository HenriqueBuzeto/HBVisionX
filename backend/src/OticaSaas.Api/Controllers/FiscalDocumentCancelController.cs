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
[Route("fiscal/documents/{documentId:guid}/cancel")]
public sealed class FiscalDocumentCancelController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalDocumentCancelController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpPost]
    [RequirePermission(Permissions.Fiscal.DocumentCancel)]
    public async Task<ActionResult> Cancel(Guid documentId, [FromBody] CancelFiscalDocumentRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var document = await _dbContext.FiscalDocuments
            .Include(fd => fd.Branch)
            .FirstOrDefaultAsync(fd => fd.Id == documentId && fd.Branch.TenantId == tenantId, cancellationToken);

        if (document == null)
        {
            return NotFound(new { message = "Documento fiscal não encontrado." });
        }

        if (document.Status != "authorized")
        {
            return BadRequest(new { message = "Apenas documentos autorizados podem ser cancelados." });
        }

        document.Status = "cancelled";
        document.CancelledAt = DateTimeOffset.UtcNow;
        document.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true, message = "Documento fiscal cancelado com sucesso." });
    }
}

public record CancelFiscalDocumentRequest(string Reason, string? Justification);
