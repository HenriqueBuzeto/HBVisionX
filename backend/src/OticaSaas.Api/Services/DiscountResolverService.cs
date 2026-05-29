using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class DiscountResolverService
{
    private readonly IDiscountResolverDbContext _dbContext;

    public DiscountResolverService(IDiscountResolverDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DiscountResolverResult> ResolveAsync(
        Guid tenantId,
        DiscountResolverRequest request,
        CancellationToken cancellationToken)
    {
        var soldAt = request.SoldAt ?? DateTimeOffset.UtcNow;
        var soldAtDate = DateOnly.FromDateTime(soldAt.UtcDateTime);

        var candidates = new List<DiscountCandidate>();

        if (request.CustomerId.HasValue)
        {
            var customerTableIds = await _dbContext.CustomerDiscountTableLinks
                .AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.DeletedAt == null && x.Active && x.CustomerId == request.CustomerId.Value)
                .Select(x => x.DiscountTableId)
                .ToListAsync(cancellationToken);

            foreach (var tableId in customerTableIds)
            {
                candidates.Add(new DiscountCandidate("customer", request.CustomerId.Value, tableId, 1));
            }
        }

        if (request.AgreementId.HasValue)
        {
            var agreementTableIds = await _dbContext.AgreementDiscountTableLinks
                .AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.DeletedAt == null && x.Active && x.AgreementId == request.AgreementId.Value)
                .Select(x => x.DiscountTableId)
                .ToListAsync(cancellationToken);

            foreach (var tableId in agreementTableIds)
            {
                candidates.Add(new DiscountCandidate("agreement", request.AgreementId.Value, tableId, 2));
            }
        }

        if (request.CustomerId.HasValue)
        {
            var groupIds = await _dbContext.CustomerGroupMemberLinks
                .AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.DeletedAt == null && x.Active && x.CustomerId == request.CustomerId.Value)
                .Select(x => x.GroupId)
                .ToListAsync(cancellationToken);

            if (groupIds.Count > 0)
            {
                var groupTableLinks = await _dbContext.CustomerGroupDiscountTableLinks
                    .AsNoTracking()
                    .Where(x => x.TenantId == tenantId && x.DeletedAt == null && x.Active && groupIds.Contains(x.CustomerGroupId))
                    .Select(x => new { x.CustomerGroupId, x.DiscountTableId })
                    .ToListAsync(cancellationToken);

                foreach (var link in groupTableLinks)
                {
                    candidates.Add(new DiscountCandidate("group", link.CustomerGroupId, link.DiscountTableId, 3));
                }
            }
        }

        var promotionTableIds = await _dbContext.DiscountTables
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null && x.Active)
            .Where(x => x.Scope == "promotion")
            .Where(x => (!x.ValidFrom.HasValue || x.ValidFrom.Value <= soldAtDate) && (!x.ValidUntil.HasValue || x.ValidUntil.Value >= soldAtDate))
            .OrderByDescending(x => x.UpdatedAt)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        foreach (var tableId in promotionTableIds)
        {
            candidates.Add(new DiscountCandidate("promotion", null, tableId, 4));
        }

        if (candidates.Count == 0)
        {
            return new DiscountResolverResult
            {
                EffectiveDiscount = null
            };
        }

        var distinctTableIds = candidates.Select(x => x.DiscountTableId).Distinct().ToList();

        var tableMap = await _dbContext.DiscountTables
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null && x.Active)
            .Where(x => distinctTableIds.Contains(x.Id))
            .Where(x => (!x.ValidFrom.HasValue || x.ValidFrom.Value <= soldAtDate) && (!x.ValidUntil.HasValue || x.ValidUntil.Value >= soldAtDate))
            .Select(x => new { x.Id, x.RequiresApproval, x.UpdatedAt, x.CreatedAt })
            .ToDictionaryAsync(x => x.Id, x => x, cancellationToken);

        var rules = await _dbContext.DiscountTableRules
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null && x.Active)
            .Where(x => distinctTableIds.Contains(x.DiscountTableId))
            .Where(x => (!x.ValidFrom.HasValue || x.ValidFrom.Value <= soldAtDate) && (!x.ValidUntil.HasValue || x.ValidUntil.Value >= soldAtDate))
            .ToListAsync(cancellationToken);

        var bestRuleByTable = rules
            .GroupBy(x => x.DiscountTableId)
            .ToDictionary(
                g => g.Key,
                g => g
                    .OrderByDescending(r => DiscountScore(r.DiscountType, r.DiscountValue))
                    .ThenByDescending(r => SpecificityRank(r))
                    .ThenByDescending(r => r.UpdatedAt)
                    .ThenByDescending(r => r.CreatedAt)
                    .First());

        DiscountCandidateResolved? best = null;

        foreach (var c in candidates)
        {
            if (!tableMap.TryGetValue(c.DiscountTableId, out var tableRow)) continue;
            if (!bestRuleByTable.TryGetValue(c.DiscountTableId, out var rule)) continue;

            var resolved = new DiscountCandidateResolved
            {
                Source = c.Source,
                SourceId = c.SourceId,
                DiscountTableId = c.DiscountTableId,
                DiscountRuleId = rule.Id,
                Priority = c.Priority,
                Specificity = SpecificityFromRule(rule),
                SpecificityRank = SpecificityRank(rule),
                DiscountType = rule.DiscountType,
                DiscountValue = rule.DiscountValue,
                DiscountScore = DiscountScore(rule.DiscountType, rule.DiscountValue),
                RequiresApproval = tableRow.RequiresApproval || rule.RequiresApproval,
                UpdatedAt = rule.UpdatedAt
            };

            if (best is null)
            {
                best = resolved;
                continue;
            }

            if (IsBetterCandidate(resolved, best))
            {
                best = resolved;
            }
        }

        if (best is null)
        {
            return new DiscountResolverResult { EffectiveDiscount = null };
        }

        return new DiscountResolverResult
        {
            EffectiveDiscount = new DiscountResolverEffectiveDiscount
            {
                Source = best.Source,
                SourceId = best.SourceId,
                DiscountTableId = best.DiscountTableId,
                DiscountRuleId = best.DiscountRuleId,
                Specificity = best.Specificity,
                DiscountType = best.DiscountType,
                DiscountValue = best.DiscountValue,
                RequiresApproval = best.RequiresApproval,
                Message = MessageFromSource(best.Source)
            }
        };
    }

    private static bool IsBetterCandidate(DiscountCandidateResolved a, DiscountCandidateResolved b)
    {
        if (a.Priority != b.Priority) return a.Priority < b.Priority;
        var discountCmp = a.DiscountScore.CompareTo(b.DiscountScore);
        if (discountCmp != 0) return discountCmp > 0;
        if (a.SpecificityRank != b.SpecificityRank) return a.SpecificityRank > b.SpecificityRank;
        return a.UpdatedAt > b.UpdatedAt;
    }

    private static decimal DiscountScore(string? discountType, decimal? discountValue)
    {
        if (!discountValue.HasValue) return 0m;
        var t = (discountType ?? "").Trim().ToLowerInvariant();
        return discountValue.Value;
    }

    private static int SpecificityRank(OticaSaas.Domain.Entities.DiscountTableRule rule)
    {
        if (rule.ProductId.HasValue) return 4;
        if (rule.ProductBrandId.HasValue) return 3;
        if (rule.ProductCategoryId.HasValue) return 2;
        return 1;
    }

    private static string SpecificityFromRule(OticaSaas.Domain.Entities.DiscountTableRule rule)
    {
        if (rule.ProductId.HasValue) return "product";
        if (rule.ProductBrandId.HasValue) return "brand";
        if (rule.ProductCategoryId.HasValue) return "category";
        return "general";
    }

    private static string MessageFromSource(string source)
    {
        return source switch
        {
            "customer" => "Tabela específica do cliente aplicada",
            "agreement" => "Tabela do convênio aplicada",
            "group" => "Tabela do grupo aplicada",
            "promotion" => "Promoção geral aplicada",
            _ => "Desconto sugerido"
        };
    }

    private sealed record DiscountCandidate(string Source, Guid? SourceId, Guid DiscountTableId, int Priority);

    private sealed class DiscountCandidateResolved
    {
        public string Source { get; init; } = string.Empty;
        public Guid? SourceId { get; init; }
        public Guid DiscountTableId { get; init; }
        public Guid DiscountRuleId { get; init; }
        public int Priority { get; init; }
        public string Specificity { get; init; } = "general";
        public int SpecificityRank { get; init; }
        public string DiscountType { get; init; } = "percentage";
        public decimal? DiscountValue { get; init; }
        public decimal DiscountScore { get; init; }
        public bool RequiresApproval { get; init; }
        public DateTimeOffset UpdatedAt { get; init; }
    }
}

public sealed class DiscountResolverRequest
{
    public DateTimeOffset? SoldAt { get; init; }
    public Guid? CustomerId { get; init; }
    public Guid? AgreementId { get; init; }
}

public sealed class DiscountResolverResult
{
    public DiscountResolverEffectiveDiscount? EffectiveDiscount { get; init; }
}

public sealed class DiscountResolverEffectiveDiscount
{
    public string Source { get; init; } = "promotion";
    public Guid? SourceId { get; init; }

    public Guid DiscountTableId { get; init; }
    public Guid DiscountRuleId { get; init; }

    public string Specificity { get; init; } = "general";

    public string DiscountType { get; init; } = "percentage";
    public decimal? DiscountValue { get; init; }
    public bool RequiresApproval { get; init; }

    public string Message { get; init; } = string.Empty;
}
