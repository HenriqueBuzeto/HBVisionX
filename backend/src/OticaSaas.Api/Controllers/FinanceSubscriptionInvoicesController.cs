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
[Route("finance/subscription-invoices")]
public sealed class FinanceSubscriptionInvoicesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FinanceSubscriptionInvoicesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<List<SubscriptionInvoice>>> List(
        [FromQuery] string? status = null,
        [FromQuery] Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var query = _dbContext.SubscriptionInvoices
            .AsNoTracking()
            .Include(si => si.Subscription)
            .Include(si => si.Branch)
            .Include(si => si.LegalEntity)
            .Where(si => si.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToLowerInvariant();
            query = query.Where(si => si.Status.ToLower() == normalizedStatus);
        }

        if (branchId.HasValue)
        {
            query = query.Where(si => si.BranchId == branchId.Value);
        }

        var invoices = await query
            .OrderByDescending(si => si.DueDate)
            .ThenByDescending(si => si.IssueDate)
            .ToListAsync(cancellationToken);

        return Ok(invoices);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SubscriptionInvoice>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var invoice = await _dbContext.SubscriptionInvoices
            .AsNoTracking()
            .Include(si => si.Subscription)
            .FirstOrDefaultAsync(si => si.Id == id && si.Subscription.TenantId == tenantId, cancellationToken);

        if (invoice == null)
        {
            return NotFound(new { message = "Fatura não encontrada." });
        }

        return Ok(invoice);
    }
}
