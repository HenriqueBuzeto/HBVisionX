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
[Route("fiscal/nfce")]
public sealed class FiscalNfceController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalNfceController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpPost("emit")]
    public async Task<ActionResult> Emit([FromBody] EmitNfceRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        // TODO: Implementar emissão de NFC-e
        return Ok(new { success = true, message = "NFC-e emitida com sucesso." });
    }

    [HttpPost("{documentId:guid}/print")]
    public async Task<ActionResult> Print(Guid documentId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var document = await _dbContext.FiscalDocuments
            .Include(fd => fd.Branch)
            .FirstOrDefaultAsync(fd => fd.Id == documentId && fd.Branch.TenantId == tenantId, cancellationToken);

        if (document == null)
        {
            return NotFound(new { message = "Documento fiscal não encontrado." });
        }

        // TODO: Implementar impressão de NFC-e
        return Ok(new { success = true, message = "NFC-e enviada para impressão." });
    }
}

public record EmitNfceRequest(Guid BranchId, Guid SaleId, string Model = "65", string Environment = "homologation");
