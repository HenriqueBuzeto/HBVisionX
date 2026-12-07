using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("admin/runtime")]
[Route("api/admin/runtime")]
public sealed class AdminController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AdminController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("sales/{id:guid}/integrity")]
    public async Task<IActionResult> GetSaleIntegrity(Guid id, CancellationToken cancellationToken)
    {
        // Buscar venda
        var sale = await _dbContext.Sales
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && s.DeletedAt == null, cancellationToken);

        if (sale == null)
        {
            return NotFound(new { message = "Venda não encontrada." });
        }

        // Buscar itens da venda
        var items = await _dbContext.SaleItems
            .AsNoTracking()
            .Where(si => si.SaleId == id && si.DeletedAt == null)
            .Select(si => new
            {
                si.Id,
                si.ProductId,
                si.Description,
                si.Quantity,
                si.UnitPrice,
                si.DiscountPercentage,
                si.DiscountValue,
                si.LineTotal
            })
            .ToListAsync(cancellationToken);

        // Buscar pagamentos da venda
        var payments = await _dbContext.SalePayments
            .AsNoTracking()
            .Where(sp => sp.SaleId == id)
            .Select(sp => new
            {
                sp.Id,
                sp.Method,
                sp.Amount,
                sp.ProviderRef,
                sp.CreatedAt
            })
            .ToListAsync(cancellationToken);

        // Buscar movimentos de estoque da venda
        var stockMovements = await _dbContext.StockMovements
            .AsNoTracking()
            .Where(sm => sm.ReferenceId == id && sm.ReferenceType == "sale" && sm.DeletedAt == null)
            .Select(sm => new
            {
                sm.Id,
                sm.ProductId,
                sm.PhysicalDelta,
                sm.PhysicalBefore,
                sm.PhysicalAfter,
                sm.MovementType,
                sm.ReferenceType,
                sm.ReferenceId,
                sm.Status,
                sm.CreatedAt
            })
            .ToListAsync(cancellationToken);

        // Buscar movimentos de caixa da venda (via CashSessionId da venda)
        var cashMovements = await _dbContext.CashMovements
            .AsNoTracking()
            .Where(cm => cm.CashSessionId == sale.CashSessionId)
            .Select(cm => new
            {
                cm.Id,
                cm.Type,
                cm.PaymentMethod,
                cm.Amount,
                cm.Description,
                cm.CashSessionId,
                cm.CreatedAt
            })
            .ToListAsync(cancellationToken);

        // Buscar documento fiscal da venda
        var fiscalDocument = await _dbContext.FiscalDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(fd => fd.SaleId == id && fd.DeletedAt == null, cancellationToken);

        FiscalDocumentDto? fiscalDocumentDto = null;
        if (fiscalDocument != null)
        {
            fiscalDocumentDto = new FiscalDocumentDto
            {
                Id = fiscalDocument.Id,
                Model = fiscalDocument.Model,
                Status = fiscalDocument.Status,
                Series = fiscalDocument.Series ?? 1,
                Number = fiscalDocument.Number,
                IssuedAt = fiscalDocument.IssuedAt,
                AuthorizedAt = fiscalDocument.AuthorizedAt,
                CancelledAt = fiscalDocument.CancelledAt
            };
        }

        // Buscar jobs fiscais da venda
        var fiscalJobs = new List<object>();
        if (fiscalDocument != null)
        {
            var jobs = await _dbContext.FiscalJobs
                .AsNoTracking()
                .Where(fj => fj.FiscalDocumentId == fiscalDocument.Id && fj.DeletedAt == null)
                .Select(fj => new
                {
                    fj.Id,
                    fj.Type,
                    fj.Status,
                    fj.Attempts,
                    fj.MaxAttempts,
                    fj.CreatedAt
                })
                .ToListAsync(cancellationToken);
            
            fiscalJobs = jobs.Cast<object>().ToList();
        }

        return Ok(new
        {
            sale = new
            {
                sale.Id,
                sale.Status,
                sale.TotalAmount,
                sale.SubtotalAmount,
                sale.DiscountAmount,
                sale.SoldAt,
                sale.CancelledAt,
                sale.CancelledBy,
                sale.CancelReason
            },
            items,
            payments,
            stockMovements,
            cashMovements,
            fiscalDocument = fiscalDocumentDto,
            fiscalJobs
        });
    }
}

public record FiscalDocumentDto
{
    public Guid Id { get; init; }
    public string Model { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int Series { get; init; }
    public int? Number { get; init; }
    public DateTimeOffset? IssuedAt { get; init; }
    public DateTimeOffset? AuthorizedAt { get; init; }
    public DateTimeOffset? CancelledAt { get; init; }
}
