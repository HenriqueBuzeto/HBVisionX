using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Api.Security.Policies;
using OticaSaas.Api.Security.Scopes;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/admin/users")]
public sealed class AdminEffectiveAccessController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPolicyEngine _policyEngine;
    private readonly IBranchAccessService _branchAccessService;

    public AdminEffectiveAccessController(
        AppDbContext db,
        IPolicyEngine policyEngine,
        IBranchAccessService branchAccessService)
    {
        _db = db;
        _policyEngine = policyEngine;
        _branchAccessService = branchAccessService;
    }

    [HttpGet("{userId:guid}/effective-access")]
    [RequirePermission(Permissions.Admin.PermissionsView)]
    public async Task<IActionResult> GetUserAdminEffectiveAccess(Guid userId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var targetUser = await _db.Users
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId && u.DeletedAt == null, cancellationToken);

        if (targetUser == null)
        {
            return NotFound(new { message = "Usuário não encontrado." });
        }



        // 1. Carregar permissões ativas
        var permissions = await _db.Permissions
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .ToListAsync(cancellationToken);

        if (permissions.Count < PermissionCatalogSeed.AllPermissions.Length)
        {
            var existingDict = permissions.ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);
            var hadNew = false;
            foreach (var cp in PermissionCatalogSeed.AllPermissions)
            {
                if (!existingDict.ContainsKey(cp.Code))
                {
                    _db.Permissions.Add(new Permission
                    {
                        Id = Guid.NewGuid(),
                        Code = cp.Code,
                        DisplayName = cp.DisplayName,
                        Description = cp.Description,
                        Module = cp.Module,
                        Resource = cp.Resource,
                        Action = cp.Action,
                        RiskLevel = cp.RiskLevel,
                        SupportsScope = cp.SupportsScope,
                        SupportsPolicy = cp.SupportsPolicy,
                        PolicyKey = cp.PolicyKey,
                        Dependencies = cp.Dependencies,
                        SortOrder = cp.SortOrder,
                        IsActive = true
                    });
                    hadNew = true;
                }
            }

            if (hadNew)
            {
                await _db.SaveChangesAsync(cancellationToken);
                permissions = await _db.Permissions
                    .AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.Module)
                    .ThenBy(p => p.Code)
                    .ToListAsync(cancellationToken);
            }
        }

        // 2. Carregar perfis do usuário com suas permissões
        var userProfiles = await _db.UserProfiles
            .AsNoTracking()
            .Include(up => up.Profile)
            .Where(up => up.TenantId == tenantId && up.UserId == userId)
            .ToListAsync(cancellationToken);

        var profileIds = userProfiles.Select(up => up.ProfileId).ToList();

        var profilePermissions = profileIds.Count > 0
            ? await _db.ProfilePermissions
                .AsNoTracking()
                .Include(pp => pp.Profile)
                .Where(pp => pp.TenantId == tenantId && profileIds.Contains(pp.ProfileId))
                .ToListAsync(cancellationToken)
            : new List<ProfilePermission>();

        var profilePermsByPermId = profilePermissions
            .GroupBy(pp => pp.PermissionId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // 3. Carregar overrides individuais do usuário
        var overrides = await _db.UserPermissionOverrides
            .AsNoTracking()
            .Where(o => o.TenantId == tenantId && o.UserId == userId)
            .ToDictionaryAsync(o => o.PermissionId, cancellationToken);

        // 4. Montar lista detalhada de permissões com explicação de decisão
        var items = new List<AdminEffectivePermissionDetailDto>();

        foreach (var p in permissions)
        {
            if (targetUser.IsTenantDirector)
            {
                items.Add(new AdminEffectivePermissionDetailDto(
                    PermissionKey: p.Code,
                    DisplayName: p.DisplayName ?? p.Code,
                    Module: p.Module,
                    Resource: p.Resource,
                    RiskLevel: p.RiskLevel,
                    Result: "ALLOW",
                    Source: "DIRECTOR_AUTHORITY",
                    SourceDetails: "Autoridade Total de Diretor do Tenant",
                    GrantedProfiles: userProfiles.Select(up => up.Profile.Name).ToList(),
                    HasUserOverride: false,
                    OverrideAccessMode: null,
                    PolicyKey: p.PolicyKey,
                    ResolvedPolicyLimit: decimal.MaxValue,
                    ScopeType: "TENANT"
                ));
                continue;
            }

            // Avaliar User Override (Precedência máxima)
            if (overrides.TryGetValue(p.Id, out var ov))
            {
                var isAllow = string.Equals(ov.AccessMode, "allow", StringComparison.OrdinalIgnoreCase);
                items.Add(new AdminEffectivePermissionDetailDto(
                    PermissionKey: p.Code,
                    DisplayName: p.DisplayName ?? p.Code,
                    Module: p.Module,
                    Resource: p.Resource,
                    RiskLevel: p.RiskLevel,
                    Result: isAllow ? "ALLOW" : "DENY",
                    Source: isAllow ? "USER_OVERRIDE_ALLOW" : "USER_OVERRIDE_DENY",
                    SourceDetails: ov.Reason ?? "Exceção configurada individualmente para este usuário",
                    GrantedProfiles: profilePermsByPermId.TryGetValue(p.Id, out var ppList) ? ppList.Where(x => x.AccessMode == "allow").Select(x => x.Profile.Name).ToList() : new List<string>(),
                    HasUserOverride: true,
                    OverrideAccessMode: ov.AccessMode,
                    PolicyKey: p.PolicyKey,
                    ResolvedPolicyLimit: ov.LimitValue,
                    ScopeType: "BRANCH"
                ));
                continue;
            }

            // Avaliar Grupos
            if (profilePermsByPermId.TryGetValue(p.Id, out var groupGrants))
            {
                var allowGrant = groupGrants.FirstOrDefault(x => string.Equals(x.AccessMode, "allow", StringComparison.OrdinalIgnoreCase));
                if (allowGrant != null)
                {
                    items.Add(new AdminEffectivePermissionDetailDto(
                        PermissionKey: p.Code,
                        DisplayName: p.DisplayName ?? p.Code,
                        Module: p.Module,
                        Resource: p.Resource,
                        RiskLevel: p.RiskLevel,
                        Result: "ALLOW",
                        Source: "GROUP_ALLOW",
                        SourceDetails: $"Concedido pelo grupo: {allowGrant.Profile.Name}",
                        GrantedProfiles: groupGrants.Where(x => x.AccessMode == "allow").Select(x => x.Profile.Name).ToList(),
                        HasUserOverride: false,
                        OverrideAccessMode: null,
                        PolicyKey: p.PolicyKey,
                        ResolvedPolicyLimit: allowGrant.LimitValue,
                        ScopeType: "BRANCH"
                    ));
                    continue;
                }
            }

            // Default DENY
            items.Add(new AdminEffectivePermissionDetailDto(
                PermissionKey: p.Code,
                DisplayName: p.DisplayName ?? p.Code,
                Module: p.Module,
                Resource: p.Resource,
                RiskLevel: p.RiskLevel,
                Result: "DENY",
                Source: "DEFAULT_DENY",
                SourceDetails: "Nenhum grupo concede e não possui override de liberação.",
                GrantedProfiles: new List<string>(),
                HasUserOverride: false,
                OverrideAccessMode: null,
                PolicyKey: p.PolicyKey,
                ResolvedPolicyLimit: null,
                ScopeType: "NONE"
            ));
        }

        // Carregar filiais
        var allowedBranchIds = await _branchAccessService.GetAllowedBranchIdsAsync(tenantId, userId, cancellationToken);
        var branches = await _db.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && (targetUser.IsTenantDirector || allowedBranchIds.Contains(b.Id)))
            .Select(b => new EffectiveBranchDto(b.Id, b.Name, b.Code))
            .ToListAsync(cancellationToken);

        // Políticas resolvidas com rastreabilidade
        var policyDetails = new List<AdminEffectivePolicyDetailDto>();
        foreach (var def in PolicyEngine.Definitions.Values)
        {
            var limit = await _policyEngine.ResolveNumericPolicyLimitAsync(tenantId, userId, def.PolicyKey, cancellationToken);
            policyDetails.Add(new AdminEffectivePolicyDetailDto(
                PolicyKey: def.PolicyKey,
                DisplayName: def.DisplayName,
                ResolutionStrategy: def.ResolutionStrategy.ToString(),
                ResolvedLimit: limit,
                Unit: def.PolicyKey.Contains("percent", StringComparison.OrdinalIgnoreCase) ? "%" : "R$",
                Source: targetUser.IsTenantDirector ? "DIRECTOR_UNLIMITED" : (limit.HasValue ? "GROUP_OR_OVERRIDE" : "NOT_CONFIGURED")
            ));
        }

        var report = new AdminEffectiveAccessReport(
            UserId: targetUser.Id,
            UserName: targetUser.Name,
            Email: targetUser.Email,
            IsTenantDirector: targetUser.IsTenantDirector,
            Status: targetUser.Status,
            AssignedProfiles: userProfiles.Select(up => new AssignedProfileDto(up.Profile.Id, up.Profile.Name, up.Profile.HierarchyLevel, up.Profile.IsSystem)).ToList(),
            Branches: branches,
            Permissions: items,
            Policies: policyDetails
        );

        return Ok(new { data = report });
    }
}

public sealed record AdminEffectivePermissionDetailDto(
    string PermissionKey,
    string DisplayName,
    string? Module,
    string? Resource,
    string? RiskLevel,
    string Result, // ALLOW, DENY
    string Source, // DIRECTOR_AUTHORITY, USER_OVERRIDE_ALLOW, USER_OVERRIDE_DENY, GROUP_ALLOW, DEFAULT_DENY
    string SourceDetails,
    List<string> GrantedProfiles,
    bool HasUserOverride,
    string? OverrideAccessMode,
    string? PolicyKey,
    decimal? ResolvedPolicyLimit,
    string ScopeType
);

public sealed record AdminEffectivePolicyDetailDto(
    string PolicyKey,
    string DisplayName,
    string ResolutionStrategy,
    decimal? ResolvedLimit,
    string Unit,
    string Source
);

public sealed record AssignedProfileDto(Guid Id, string Name, int HierarchyLevel, bool IsSystem);

public sealed record AdminEffectiveAccessReport(
    Guid UserId,
    string UserName,
    string Email,
    bool IsTenantDirector,
    string Status,
    List<AssignedProfileDto> AssignedProfiles,
    List<EffectiveBranchDto> Branches,
    List<AdminEffectivePermissionDetailDto> Permissions,
    List<AdminEffectivePolicyDetailDto> Policies
);
