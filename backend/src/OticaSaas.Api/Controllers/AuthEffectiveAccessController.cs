using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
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
[Route("auth")]
public sealed class AuthEffectiveAccessController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPolicyEngine _policyEngine;
    private readonly IBranchAccessService _branchAccessService;

    public AuthEffectiveAccessController(
        AppDbContext db,
        IPolicyEngine policyEngine,
        IBranchAccessService branchAccessService)
    {
        _db = db;
        _policyEngine = policyEngine;
        _branchAccessService = branchAccessService;
    }

    [HttpGet("me/effective-access")]
    public async Task<IActionResult> GetMyEffectiveAccess(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var user = await _db.Users
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId && u.DeletedAt == null, cancellationToken);

        if (user == null || user.IsLocked || !string.Equals(user.Status, "active", StringComparison.OrdinalIgnoreCase))
        {
            return Unauthorized(new { message = "Usuário inativo ou não encontrado." });
        }



        // Carregar catálogo de permissões ativas em lote
        var allPermissions = await _db.Permissions
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .ToListAsync(cancellationToken);

        // Carregar perfis vinculados ao usuário
        var userProfiles = await _db.UserProfiles
            .Include(up => up.Profile)
            .AsNoTracking()
            .Where(up => up.TenantId == tenantId && up.UserId == userId)
            .ToListAsync(cancellationToken);

        var userProfileIds = userProfiles.Select(up => up.ProfileId).ToList();

        var primaryProfile = userProfiles
            .Select(up => up.Profile)
            .FirstOrDefault(p => p != null && !string.IsNullOrWhiteSpace(p.Name));

        string resolvedRole = user.IsTenantDirector ? "administrador" : (primaryProfile?.Name?.ToLowerInvariant() ?? "vendedor");
        string resolvedGroupName = user.IsTenantDirector
            ? "Diretor"
            : (primaryProfile?.Name ?? user.JobTitle ?? "Vendedor");

        var profilePermissions = userProfileIds.Count > 0
            ? await _db.ProfilePermissions
                .AsNoTracking()
                .Where(pp => pp.TenantId == tenantId && userProfileIds.Contains(pp.ProfileId) && pp.AccessMode == "allow")
                .Select(pp => pp.PermissionId)
                .ToListAsync(cancellationToken)
            : new List<Guid>();

        var allowedFromProfiles = profilePermissions.ToHashSet();

        // Carregar overrides individuais
        var userOverrides = await _db.UserPermissionOverrides
            .AsNoTracking()
            .Where(upo => upo.TenantId == tenantId && upo.UserId == userId)
            .ToDictionaryAsync(upo => upo.PermissionId, cancellationToken);

        // Mapear resultado de cada permissão
        var permissionsMap = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var perm in allPermissions)
        {
            if (user.IsTenantDirector)
            {
                permissionsMap[perm.Code] = true;
                continue;
            }

            if (userOverrides.TryGetValue(perm.Id, out var ov))
            {
                permissionsMap[perm.Code] = string.Equals(ov.AccessMode, "allow", StringComparison.OrdinalIgnoreCase);
                continue;
            }

            permissionsMap[perm.Code] = allowedFromProfiles.Contains(perm.Id);
        }

        // Carregar filiais autorizadas
        var allowedBranchIds = await _branchAccessService.GetAllowedBranchIdsAsync(tenantId, userId, cancellationToken);
        var branchList = await _db.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null && allowedBranchIds.Contains(b.Id))
            .OrderBy(b => b.Name)
            .Select(b => new EffectiveBranchDto(b.Id, b.Name, b.Code))
            .ToListAsync(cancellationToken);

        // Resolução de Policies chave
        var policiesMap = new Dictionary<string, EffectivePolicyDto>(StringComparer.OrdinalIgnoreCase);
        foreach (var def in PolicyEngine.Definitions.Values)
        {
            var limit = await _policyEngine.ResolveNumericPolicyLimitAsync(tenantId, userId, def.PolicyKey, cancellationToken);
            policiesMap[def.PolicyKey] = new EffectivePolicyDto(
                Configured: limit.HasValue,
                Value: limit,
                Unit: def.PolicyKey.Contains("percent", StringComparison.OrdinalIgnoreCase) ? "PERCENT" : "CURRENCY",
                DisplayName: def.DisplayName
            );
        }

        // Scopes por recurso padrão
        var scopesMap = new Dictionary<string, EffectiveScopeDto>(StringComparer.OrdinalIgnoreCase)
        {
            ["sales.view"] = new(user.IsTenantDirector ? "TENANT" : "BRANCH", allowedBranchIds.ToList()),
            ["stock.view"] = new(user.IsTenantDirector ? "TENANT" : "BRANCH", allowedBranchIds.ToList()),
            ["customers.view"] = new("TENANT", new List<Guid>()),
            ["finance.dre.view"] = new("TENANT", new List<Guid>())
        };

        // Capacidades de Delegação (Management Ceiling)
        var delegation = new EffectiveDelegationDto(
            CanManageUsers: permissionsMap.GetValueOrDefault(Permissions.Admin.UsersManage, false),
            CanManagePermissions: permissionsMap.GetValueOrDefault(Permissions.Admin.PermissionsManage, false),
            IsDirector: user.IsTenantDirector
        );

        var response = new EffectiveAccessResponse(
            User: new EffectiveUserDto(user.Id, user.Name, user.Email, user.IsTenantDirector, user.AuthRevision, user.PrimaryBranchId, resolvedRole, resolvedGroupName, user.JobTitle),
            Permissions: permissionsMap,
            Scopes: scopesMap,
            Policies: policiesMap,
            Branches: branchList,
            Delegation: delegation
        );

        return Ok(new { data = response });
    }
}

public sealed record EffectiveUserDto(
    Guid Id,
    string Name,
    string Email,
    bool IsTenantDirector,
    int AuthRevision,
    Guid? PrimaryBranchId,
    string? Role,
    string? GroupName,
    string? JobTitle
);
public sealed record EffectiveBranchDto(Guid Id, string Name, string? Code);
public sealed record EffectivePolicyDto(bool Configured, decimal? Value, string Unit, string DisplayName);
public sealed record EffectiveScopeDto(string Type, List<Guid> BranchIds);
public sealed record EffectiveDelegationDto(bool CanManageUsers, bool CanManagePermissions, bool IsDirector);
public sealed record EffectiveAccessResponse(
    EffectiveUserDto User,
    Dictionary<string, bool> Permissions,
    Dictionary<string, EffectiveScopeDto> Scopes,
    Dictionary<string, EffectivePolicyDto> Policies,
    List<EffectiveBranchDto> Branches,
    EffectiveDelegationDto Delegation
);
