using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Contracts.Customers.Agreements.Links;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
public sealed class CustomerAgreementLinksController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public CustomerAgreementLinksController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("customers/{customerId:guid}/agreements")]
    [HttpGet("api/customers/{customerId:guid}/agreements")]
    [RequirePermission(Permissions.Customers.AgreementsView)]
    public async Task<IActionResult> ListByCustomer(Guid customerId, CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var links = await _dbContext.CustomerAgreementLinks
            .AsNoTracking()
            .Include(x => x.Agreement)
            .Where(x => x.TenantId == tenantId && x.CustomerId == customerId && x.DeletedAt == null)
            .OrderByDescending(x => x.IsPrimary)
            .ThenByDescending(x => x.Active)
            .Select(x => new CustomerAgreementLinkDto
            {
                Id = x.Id,
                CustomerId = x.CustomerId,
                AgreementId = x.AgreementId,
                AgreementName = x.Agreement != null ? x.Agreement.Name : string.Empty,
                AgreementCode = x.Agreement != null ? x.Agreement.Code : null,
                CardNumber = x.CardNumber,
                ValidUntil = x.ValidUntil,
                IsPrimary = x.IsPrimary,
                Active = x.Active,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync(ct);

        return Ok(links);
    }

    [HttpGet("customer-agreements/{agreementId:guid}/beneficiaries")]
    [HttpGet("api/customer-agreements/{agreementId:guid}/beneficiaries")]
    [RequirePermission(Permissions.Customers.AgreementsView)]
    public async Task<IActionResult> ListByAgreement(Guid agreementId, CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var canViewSensitive = User.HasClaim(c => c.Type == "permission" && (c.Value == Permissions.Customers.SensitiveDataView || c.Value == "*"));

        var rawLinks = await _dbContext.CustomerAgreementLinks
            .AsNoTracking()
            .Include(x => x.Customer)
            .Where(x => x.TenantId == tenantId && x.AgreementId == agreementId && x.DeletedAt == null)
            .OrderByDescending(x => x.Active)
            .ThenBy(x => x.CreatedAt)
            .Select(x => new
            {
                x.Id,
                x.CustomerId,
                CustomerName = x.Customer != null ? x.Customer.Name : "Cliente",
                CustomerCpf = x.Customer != null ? x.Customer.Cpf : null,
                x.CardNumber,
                x.ValidUntil,
                x.IsPrimary,
                x.Active,
                x.CreatedAt
            })
            .ToListAsync(ct);

        var links = rawLinks.Select(x => new AgreementBeneficiaryItemDto
        {
            LinkId = x.Id,
            CustomerId = x.CustomerId,
            CustomerName = x.CustomerName,
            CustomerDocument = canViewSensitive ? x.CustomerCpf : MaskDocument(x.CustomerCpf),
            CardNumber = canViewSensitive ? x.CardNumber : MaskCardNumber(x.CardNumber),
            ValidUntil = x.ValidUntil,
            IsPrimary = x.IsPrimary,
            Active = x.Active,
            CreatedAt = x.CreatedAt
        }).ToList();

        return Ok(links);
    }

    private static string? MaskDocument(string? doc)
    {
        if (string.IsNullOrWhiteSpace(doc)) return null;
        var clean = doc.Trim();
        if (clean.Length <= 4) return "****";
        return new string('*', clean.Length - 4) + clean.Substring(clean.Length - 4);
    }

    private static string? MaskCardNumber(string? card)
    {
        if (string.IsNullOrWhiteSpace(card)) return null;
        var clean = card.Trim();
        if (clean.Length <= 4) return "****";
        return new string('*', clean.Length - 4) + clean.Substring(clean.Length - 4);
    }

    [HttpPost("customers/{customerId:guid}/agreements")]
    [HttpPost("api/customers/{customerId:guid}/agreements")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> LinkCustomer(Guid customerId, [FromBody] UpsertCustomerAgreementLinkRequest req, CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var customerExists = await _dbContext.Customers
            .AnyAsync(x => x.Id == customerId && x.TenantId == tenantId && x.DeletedAt == null, ct);

        if (!customerExists)
            return NotFound(new { message = "Cliente não encontrado." });

        var agreement = await _dbContext.CustomerAgreements
            .FirstOrDefaultAsync(x => x.Id == req.AgreementId && x.TenantId == tenantId && x.DeletedAt == null, ct);

        if (agreement == null)
            return NotFound(new { message = "Convênio não encontrado." });

        // If marked primary, unset other primaries for this customer
        if (req.IsPrimary)
        {
            var otherPrimaries = await _dbContext.CustomerAgreementLinks
                .Where(x => x.TenantId == tenantId && x.CustomerId == customerId && x.IsPrimary && x.DeletedAt == null)
                .ToListAsync(ct);

            foreach (var op in otherPrimaries)
            {
                op.IsPrimary = false;
                op.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }

        var link = new CustomerAgreementLink
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,
            AgreementId = req.AgreementId,
            CardNumber = req.CardNumber?.Trim(),
            ValidUntil = req.ValidUntil,
            IsPrimary = req.IsPrimary,
            Active = req.Active,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CustomerAgreementLinks.Add(link);
        await _dbContext.SaveChangesAsync(ct);

        return Created($"api/customers/{customerId}/agreements/{link.Id}", new CustomerAgreementLinkDto
        {
            Id = link.Id,
            CustomerId = link.CustomerId,
            AgreementId = link.AgreementId,
            AgreementName = agreement.Name,
            AgreementCode = agreement.Code,
            CardNumber = link.CardNumber,
            ValidUntil = link.ValidUntil,
            IsPrimary = link.IsPrimary,
            Active = link.Active,
            CreatedAt = link.CreatedAt,
            UpdatedAt = link.UpdatedAt
        });
    }

    [HttpDelete("customers/{customerId:guid}/agreements/{linkId:guid}")]
    [HttpDelete("api/customers/{customerId:guid}/agreements/{linkId:guid}")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> Unlink(Guid customerId, Guid linkId, CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var link = await _dbContext.CustomerAgreementLinks
            .FirstOrDefaultAsync(x => x.Id == linkId && x.CustomerId == customerId && x.TenantId == tenantId && x.DeletedAt == null, ct);

        if (link == null)
            return NotFound(new { message = "Vínculo de convênio não encontrado." });

        link.DeletedAt = DateTimeOffset.UtcNow;
        link.Active = false;
        link.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(ct);

        return NoContent();
    }
}

public sealed class AgreementBeneficiaryItemDto
{
    public Guid LinkId { get; init; }
    public Guid CustomerId { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string? CustomerDocument { get; init; }
    public string? CardNumber { get; init; }
    public DateOnly? ValidUntil { get; init; }
    public bool IsPrimary { get; init; }
    public bool Active { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
