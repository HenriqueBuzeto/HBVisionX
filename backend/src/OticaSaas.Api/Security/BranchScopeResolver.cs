using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Security;

public enum BranchScopeMode
{
    Local,
    Group,
    Global
}

public sealed record BranchScopeContext(BranchScopeMode Mode, Guid? LocalBranchId, IReadOnlyList<Guid> AllowedBranchIds);

public sealed class BranchScopeResolver
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<BranchScopeResolver> _logger;

    public BranchScopeResolver(AppDbContext dbContext, ILogger<BranchScopeResolver> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<BranchScopeContext> ResolveAsync(Guid tenantId, Guid userId, IHeaderDictionary headers, CancellationToken cancellationToken)
    {
        var (localBranchId, localBranchSource) = await ResolveLocalBranchIdAsync(tenantId, userId, headers, cancellationToken);

        _logger.LogInformation(
            "[BranchScopeResolver] resolved local branch {LocalBranchId} (source={Source}) for user {UserId} tenant {TenantId}",
            localBranchId,
            localBranchSource,
            userId,
            tenantId);

        var hasGlobal = await _dbContext.UserScopes
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.DeletedAt == null && x.Status == "active")
            .AnyAsync(x => x.ScopeType == "global" && (x.ScopeKey == "all" || x.ScopeKey == "*"), cancellationToken);

        if (hasGlobal)
        {
            _logger.LogInformation(
                "[BranchScopeResolver] scope mode {Mode} for user {UserId} tenant {TenantId}",
                BranchScopeMode.Global,
                userId,
                tenantId);
            return new BranchScopeContext(BranchScopeMode.Global, localBranchId, Array.Empty<Guid>());
        }

        var allowedBranches = await _dbContext.UserScopes
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.DeletedAt == null && x.Status == "active")
            .Where(x => x.ScopeType == "branch")
            .Select(x => x.ScopeKey)
            .ToListAsync(cancellationToken);

        var allowedIds = new List<Guid>(allowedBranches.Count);
        foreach (var raw in allowedBranches)
        {
            if (Guid.TryParse(raw, out var id))
            {
                allowedIds.Add(id);
            }
        }

        if (allowedIds.Count > 0)
        {
            _logger.LogInformation(
                "[BranchScopeResolver] scope mode {Mode} allowedBranches={Count} for user {UserId} tenant {TenantId}",
                BranchScopeMode.Group,
                allowedIds.Count,
                userId,
                tenantId);
            return new BranchScopeContext(BranchScopeMode.Group, localBranchId, allowedIds);
        }

        _logger.LogInformation(
            "[BranchScopeResolver] scope mode {Mode} (no allowed branches) for user {UserId} tenant {TenantId}",
            BranchScopeMode.Local,
            userId,
            tenantId);
        return new BranchScopeContext(BranchScopeMode.Local, localBranchId, Array.Empty<Guid>());
    }

    private async Task<(Guid? LocalBranchId, string Source)> ResolveLocalBranchIdAsync(Guid tenantId, Guid userId, IHeaderDictionary headers, CancellationToken cancellationToken)
    {
        const string branchIdHeader = "X-Branch-Id";

        if (headers.TryGetValue(branchIdHeader, out var headerValue))
        {
            if (headerValue.Count == 1 && Guid.TryParse(headerValue.FirstOrDefault(), out var branchId) &&
                await new OticaSaas.Api.Security.Scopes.BranchAccessService(_dbContext).IsBranchAllowedAsync(tenantId, userId, branchId, cancellationToken))
                return (branchId, "header");
            return (null, "denied_header");
        }

        var primaryBranchId = await _dbContext.Users
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Id == userId && x.DeletedAt == null)
            .Select(x => x.PrimaryBranchId)
            .FirstOrDefaultAsync(cancellationToken);

        return (primaryBranchId, primaryBranchId.HasValue ? "user.primary" : "missing");
    }
}
