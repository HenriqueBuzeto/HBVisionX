using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Contracts.Customers.Agreements;
using OticaSaas.Api.Security;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
public sealed class CustomerAgreementsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public CustomerAgreementsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("customer-agreements")]
    [HttpGet("api/customer-agreements")]
    [RequirePermission(Permissions.Customers.AgreementsView)]
    public async Task<IActionResult> List(
        [FromQuery] string? query,
        [FromQuery] bool? active,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var q = _dbContext.CustomerAgreements
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(x => x.Name.ToLower().Contains(term) || (x.Code != null && x.Code.ToLower().Contains(term)));
        }

        if (active.HasValue)
        {
            q = q.Where(x => x.Active == active.Value);
        }

        var total = await q.CountAsync(ct);

        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 20;
        if (pageSize > 100) pageSize = 100;

        var items = await q
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CustomerAgreementDto
            {
                Id = x.Id,
                Name = x.Name,
                Code = x.Code,
                Description = x.Description,
                DiscountType = x.DiscountType,
                DiscountValue = x.DiscountValue,
                RequiresAuthorization = x.RequiresAuthorization,
                RequiresCardNumber = x.RequiresCardNumber,
                ValidityStart = x.ValidityStart,
                ValidityEnd = x.ValidityEnd,
                MaxDiscountPercentage = x.MaxDiscountPercentage,
                Active = x.Active,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .ToListAsync(ct);

        return Ok(new CustomerAgreementListResponse
        {
            Items = items
        });
    }

    [HttpGet("customer-agreements/{id:guid}")]
    [HttpGet("api/customer-agreements/{id:guid}")]
    [RequirePermission(Permissions.Customers.AgreementsView)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var agreement = await _dbContext.CustomerAgreements
            .AsNoTracking()
            .Where(x => x.Id == id && x.TenantId == tenantId && x.DeletedAt == null)
            .Select(x => new CustomerAgreementDto
            {
                Id = x.Id,
                Name = x.Name,
                Code = x.Code,
                Description = x.Description,
                DiscountType = x.DiscountType,
                DiscountValue = x.DiscountValue,
                RequiresAuthorization = x.RequiresAuthorization,
                RequiresCardNumber = x.RequiresCardNumber,
                ValidityStart = x.ValidityStart,
                ValidityEnd = x.ValidityEnd,
                MaxDiscountPercentage = x.MaxDiscountPercentage,
                Active = x.Active,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt
            })
            .FirstOrDefaultAsync(ct);

        if (agreement == null)
            return NotFound(new { message = "Convênio não encontrado." });

        return Ok(agreement);
    }

    [HttpPost("customer-agreements")]
    [HttpPost("api/customer-agreements")]
    [RequirePermission(Permissions.Customers.Create)]
    public async Task<IActionResult> Create([FromBody] UpsertCustomerAgreementRequest req, CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { message = "O nome do convênio é obrigatório." });

        var agreement = new CustomerAgreement
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = req.Name.Trim(),
            Code = string.IsNullOrWhiteSpace(req.Code) ? null : req.Code.Trim(),
            Description = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim(),
            DiscountType = string.IsNullOrWhiteSpace(req.DiscountType) ? "percentage" : req.DiscountType.Trim().ToLower(),
            DiscountValue = req.DiscountValue,
            RequiresAuthorization = req.RequiresAuthorization,
            RequiresCardNumber = req.RequiresCardNumber,
            ValidityStart = req.ValidityStart,
            ValidityEnd = req.ValidityEnd,
            MaxDiscountPercentage = req.MaxDiscountPercentage,
            Active = req.Active,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.CustomerAgreements.Add(agreement);
        await _dbContext.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = agreement.Id }, new CustomerAgreementDto
        {
            Id = agreement.Id,
            Name = agreement.Name,
            Code = agreement.Code,
            Description = agreement.Description,
            DiscountType = agreement.DiscountType,
            DiscountValue = agreement.DiscountValue,
            RequiresAuthorization = agreement.RequiresAuthorization,
            RequiresCardNumber = agreement.RequiresCardNumber,
            ValidityStart = agreement.ValidityStart,
            ValidityEnd = agreement.ValidityEnd,
            MaxDiscountPercentage = agreement.MaxDiscountPercentage,
            Active = agreement.Active,
            CreatedAt = agreement.CreatedAt,
            UpdatedAt = agreement.UpdatedAt
        });
    }

    [HttpPut("customer-agreements/{id:guid}")]
    [HttpPut("api/customer-agreements/{id:guid}")]
    [RequirePermission(Permissions.Customers.Edit)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpsertCustomerAgreementRequest req, CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var agreement = await _dbContext.CustomerAgreements
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && x.DeletedAt == null, ct);

        if (agreement == null)
            return NotFound(new { message = "Convênio não encontrado." });

        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { message = "O nome do convênio é obrigatório." });

        agreement.Name = req.Name.Trim();
        agreement.Code = string.IsNullOrWhiteSpace(req.Code) ? null : req.Code.Trim();
        agreement.Description = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim();
        agreement.DiscountType = string.IsNullOrWhiteSpace(req.DiscountType) ? "percentage" : req.DiscountType.Trim().ToLower();
        agreement.DiscountValue = req.DiscountValue;
        agreement.RequiresAuthorization = req.RequiresAuthorization;
        agreement.RequiresCardNumber = req.RequiresCardNumber;
        agreement.ValidityStart = req.ValidityStart;
        agreement.ValidityEnd = req.ValidityEnd;
        agreement.MaxDiscountPercentage = req.MaxDiscountPercentage;
        agreement.Active = req.Active;
        agreement.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(ct);

        return Ok(new CustomerAgreementDto
        {
            Id = agreement.Id,
            Name = agreement.Name,
            Code = agreement.Code,
            Description = agreement.Description,
            DiscountType = agreement.DiscountType,
            DiscountValue = agreement.DiscountValue,
            RequiresAuthorization = agreement.RequiresAuthorization,
            RequiresCardNumber = agreement.RequiresCardNumber,
            ValidityStart = agreement.ValidityStart,
            ValidityEnd = agreement.ValidityEnd,
            MaxDiscountPercentage = agreement.MaxDiscountPercentage,
            Active = agreement.Active,
            CreatedAt = agreement.CreatedAt,
            UpdatedAt = agreement.UpdatedAt
        });
    }

    [HttpDelete("customer-agreements/{id:guid}")]
    [HttpDelete("api/customer-agreements/{id:guid}")]
    [RequirePermission(Permissions.Customers.Delete)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var agreement = await _dbContext.CustomerAgreements
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && x.DeletedAt == null, ct);

        if (agreement == null)
            return NotFound(new { message = "Convênio não encontrado." });

        agreement.DeletedAt = DateTimeOffset.UtcNow;
        agreement.Active = false;
        agreement.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(ct);

        return NoContent();
    }

    /// <summary>
    /// Resumo comercial executivo com indicadores consolidados para a cabine comercial (/comercial/convenios).
    /// </summary>
    [HttpGet("api/commercial/agreements/summary")]
    [RequirePermission(Permissions.Customers.AgreementsView)]
    public async Task<IActionResult> GetCommercialSummary(CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var agreements = await _dbContext.CustomerAgreements
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .OrderByDescending(x => x.Active)
            .ThenBy(x => x.Name)
            .ToListAsync(ct);

        var agreementIds = agreements.Select(a => a.Id).ToList();

        // Quantidade de beneficiários ativos vinculados por convênio
        var linkCounts = await _dbContext.CustomerAgreementLinks
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null && x.Active && agreementIds.Contains(x.AgreementId))
            .GroupBy(x => x.AgreementId)
            .Select(g => new { AgreementId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.AgreementId, g => g.Count, ct);

        // Uso histórico em vendas registradas em ConventionUsages
        var conventionUsages = await _dbContext.ConventionUsages
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .GroupBy(x => x.ConventionId)
            .Select(g => new
            {
                ConventionId = g.Key,
                TotalDiscount = g.Sum(u => u.DiscountApplied),
                UsageCount = g.Count()
            })
            .ToListAsync(ct);

        var conventionDiscountMap = conventionUsages.ToDictionary(u => u.ConventionId, u => u.TotalDiscount);
        var conventionCountMap = conventionUsages.ToDictionary(u => u.ConventionId, u => u.UsageCount);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var items = agreements.Select(a =>
        {
            var isExpired = a.ValidityEnd.HasValue && a.ValidityEnd.Value < today;
            var status = !a.Active ? "INACTIVE" : isExpired ? "EXPIRED" : "ACTIVE";

            // Se houver histórico mapeado pelo ID direto ou tabela associada
            var totalDiscount = conventionDiscountMap.TryGetValue(a.Id, out var disc) ? disc : 0m;
            var usageCount = conventionCountMap.TryGetValue(a.Id, out var uc) ? uc : 0;
            var beneficiaries = linkCounts.TryGetValue(a.Id, out var cnt) ? cnt : 0;

            return new CommercialAgreementItemDto
            {
                Id = a.Id,
                Name = a.Name,
                Code = a.Code,
                Description = a.Description,
                DiscountType = a.DiscountType,
                DiscountValue = a.DiscountValue ?? 0m,
                MaxDiscountPercentage = a.MaxDiscountPercentage,
                ActiveBeneficiariesCount = beneficiaries,
                TotalDiscountGrantedAmount = totalDiscount,
                SalesUsageCount = usageCount,
                RequiresAuthorization = a.RequiresAuthorization,
                RequiresCardNumber = a.RequiresCardNumber,
                ValidityStart = a.ValidityStart,
                ValidityEnd = a.ValidityEnd,
                Status = status
            };
        }).ToList();

        var totalActiveAgreements = items.Count(x => x.Status == "ACTIVE");
        var totalBeneficiaries = linkCounts.Values.Sum();
        var totalDiscountsGranted = conventionUsages.Sum(x => x.TotalDiscount);
        var totalSalesUtilized = conventionUsages.Sum(x => x.UsageCount);

        var hasPricingRules = await _dbContext.AgreementDiscountTableLinks
            .AsNoTracking()
            .AnyAsync(x => x.TenantId == tenantId && x.DeletedAt == null && x.Active, ct);

        var summary = new CommercialAgreementsSummaryDto
        {
            TotalAgreements = agreements.Count,
            ActiveAgreementsCount = totalActiveAgreements,
            TotalBeneficiaries = totalBeneficiaries,
            TotalDiscountGrantedAmount = totalDiscountsGranted,
            TotalSalesUtilized = totalSalesUtilized,
            PricingIntegrationStatus = hasPricingRules ? "CONFIGURED" : "NOT_CONFIGURED",
            Items = items
        };

        return Ok(summary);
    }

    /// <summary>
    /// Consulta de elegibilidade comercial de cliente para convênios no Balcão/PDV.
    /// </summary>
    [HttpGet("api/commercial/agreements/eligibility")]
    [RequirePermission(Permissions.Customers.AgreementsView)]
    public async Task<IActionResult> CheckEligibility([FromQuery] Guid customerId, CancellationToken ct = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        if (customerId == Guid.Empty)
            return BadRequest(new { message = "CustomerId é obrigatório." });

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var links = await _dbContext.CustomerAgreementLinks
            .AsNoTracking()
            .Include(x => x.Agreement)
            .Where(x => x.TenantId == tenantId && x.CustomerId == customerId && x.DeletedAt == null && x.Active)
            .ToListAsync(ct);

        var validLinks = links.Where(l =>
            l.Agreement != null &&
            l.Agreement.Active &&
            (!l.ValidUntil.HasValue || l.ValidUntil.Value >= today) &&
            (!l.Agreement.ValidityStart.HasValue || l.Agreement.ValidityStart.Value <= today) &&
            (!l.Agreement.ValidityEnd.HasValue || l.Agreement.ValidityEnd.Value >= today)
        ).Select(l => new CustomerEligibilityDto
        {
            LinkId = l.Id,
            AgreementId = l.AgreementId,
            AgreementName = l.Agreement!.Name,
            AgreementCode = l.Agreement.Code,
            CardNumber = l.CardNumber,
            DiscountType = l.Agreement.DiscountType,
            DiscountValue = l.Agreement.DiscountValue ?? 0m,
            RequiresAuthorization = l.Agreement.RequiresAuthorization,
            RequiresCardNumber = l.Agreement.RequiresCardNumber,
            IsPrimary = l.IsPrimary,
            ValidUntil = l.ValidUntil ?? l.Agreement.ValidityEnd
        }).ToList();

        return Ok(new CustomerEligibilityResponseDto
        {
            CustomerId = customerId,
            HasActiveAgreement = validLinks.Count > 0,
            Agreements = validLinks
        });
    }
}

public sealed class CommercialAgreementsSummaryDto
{
    public int TotalAgreements { get; init; }
    public int ActiveAgreementsCount { get; init; }
    public int TotalBeneficiaries { get; init; }
    public decimal TotalDiscountGrantedAmount { get; init; }
    public int TotalSalesUtilized { get; init; }
    public string PricingIntegrationStatus { get; init; } = "ACTIVE";
    public List<CommercialAgreementItemDto> Items { get; init; } = [];
}

public sealed class CommercialAgreementItemDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public string? Description { get; init; }
    public string DiscountType { get; init; } = "percentage";
    public decimal DiscountValue { get; init; }
    public decimal? MaxDiscountPercentage { get; init; }
    public int ActiveBeneficiariesCount { get; init; }
    public decimal TotalDiscountGrantedAmount { get; init; }
    public int SalesUsageCount { get; init; }
    public bool RequiresAuthorization { get; init; }
    public bool RequiresCardNumber { get; init; }
    public DateOnly? ValidityStart { get; init; }
    public DateOnly? ValidityEnd { get; init; }
    public string Status { get; init; } = "ACTIVE";
}

public sealed class CustomerEligibilityResponseDto
{
    public Guid CustomerId { get; init; }
    public bool HasActiveAgreement { get; init; }
    public List<CustomerEligibilityDto> Agreements { get; init; } = [];
}

public sealed class CustomerEligibilityDto
{
    public Guid LinkId { get; init; }
    public Guid AgreementId { get; init; }
    public string AgreementName { get; init; } = string.Empty;
    public string? AgreementCode { get; init; }
    public string? CardNumber { get; init; }
    public string DiscountType { get; init; } = "percentage";
    public decimal DiscountValue { get; init; }
    public bool RequiresAuthorization { get; init; }
    public bool RequiresCardNumber { get; init; }
    public bool IsPrimary { get; init; }
    public DateOnly? ValidUntil { get; init; }
}
