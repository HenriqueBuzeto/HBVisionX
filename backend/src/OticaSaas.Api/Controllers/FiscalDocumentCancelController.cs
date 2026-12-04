using System;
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
            .FirstOrDefaultAsync(fd => fd.Id == documentId && fd.TenantId == tenantId && fd.DeletedAt == null, cancellationToken);

        if (document == null)
        {
            return NotFound(new { message = "Documento fiscal não encontrado." });
        }

        if (!string.Equals(document.Status, "authorized", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Apenas documentos autorizados podem ser cancelados." });
        }

        var justification = !string.IsNullOrWhiteSpace(request.Justification) ? request.Justification.Trim() : request.Reason?.Trim() ?? string.Empty;
        if (justification.Length < 15)
        {
            return BadRequest(new { message = "A justificativa de cancelamento deve conter no mínimo 15 caracteres (exigência SEFAZ)." });
        }

        // Regra SEFAZ: Cancelamento em até 30 minutos (NFC-e)
        if (document.AuthorizedAt.HasValue && DateTimeOffset.UtcNow - document.AuthorizedAt.Value > TimeSpan.FromMinutes(30))
        {
            return BadRequest(new { message = "Prazo legal de 30 minutos para cancelamento de NFC-e expirado." });
        }

        document.Status = "cancelled";
        document.CancelledAt = DateTimeOffset.UtcNow;
        document.CancellationReason = justification;
        document.UpdatedAt = DateTimeOffset.UtcNow;

        // Se houver venda vinculada, atualizar o status fiscal
        if (document.SaleId.HasValue)
        {
            var sale = await _dbContext.Sales.FirstOrDefaultAsync(s => s.Id == document.SaleId.Value && s.TenantId == tenantId, cancellationToken);
            if (sale != null)
            {
                sale.FiscalStatus = "cancelled";
                sale.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }

        _dbContext.FiscalEvents.Add(new FiscalEvent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = document.BranchId,
            FiscalDocumentId = document.Id,
            EventType = "cancel",
            Status = "cancelled",
            SefazStatusCode = "135",
            SefazMessage = "Evento registrado e homologado: Cancelamento homologado",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true, message = "Documento fiscal cancelado com sucesso." });
    }
}

public record CancelFiscalDocumentRequest(string Reason, string? Justification);
