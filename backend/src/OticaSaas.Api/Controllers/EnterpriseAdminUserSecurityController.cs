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
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/admin/enterprise-users")]
public sealed class EnterpriseAdminUserSecurityController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPermissionEngine _permissionEngine;
    private readonly IManagementCeilingGuard _ceilingGuard;

    public EnterpriseAdminUserSecurityController(
        AppDbContext db,
        IPermissionEngine permissionEngine,
        IManagementCeilingGuard ceilingGuard)
    {
        _db = db;
        _permissionEngine = permissionEngine;
        _ceilingGuard = ceilingGuard;
    }

    [HttpGet("{userId:guid}/summary")]
    [RequirePermission(Permissions.Admin.UsersView)]
    public async Task<IActionResult> GetUserSecuritySummary(Guid userId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId && u.DeletedAt == null, cancellationToken);

        if (user == null) return NotFound(new { message = "Usuário não encontrado." });

        var assignedProfiles = await _db.UserProfiles
            .AsNoTracking()
            .Include(up => up.Profile)
            .Where(up => up.TenantId == tenantId && up.UserId == userId)
            .Select(up => new
            {
                up.Profile.Id,
                up.Profile.Name,
                up.Profile.Description,
                up.Profile.Status,
                up.Profile.IsSystem,
                up.Profile.HierarchyLevel,
                up.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var individualOverrides = await _db.UserPermissionOverrides
            .AsNoTracking()
            .Include(o => o.Permission)
            .Where(o => o.TenantId == tenantId && o.UserId == userId)
            .Select(o => new
            {
                o.PermissionId,
                o.Permission.Code,
                o.Permission.DisplayName,
                o.AccessMode,
                o.LimitValue,
                o.LimitPayload,
                o.Reason,
                o.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        var branchAccesses = await _db.UserBranchAccesses
            .AsNoTracking()
            .Include(ba => ba.Branch)
            .Where(ba => ba.TenantId == tenantId && ba.UserId == userId)
            .Select(ba => new
            {
                ba.BranchId,
                ba.Branch.Name,
                ba.Branch.Code,
                ba.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            data = new
            {
                user.Id,
                user.Name,
                user.Email,
                user.Status,
                user.IsTenantDirector,
                user.AuthRevision,
                user.PrimaryBranchId,
                Profiles = assignedProfiles,
                Overrides = individualOverrides,
                BranchAccesses = branchAccesses
            }
        });
    }

    [HttpPut("{userId:guid}/groups")]
    [RequirePermission(Permissions.Admin.UsersManage)]
    public async Task<IActionResult> SetUserGroups(Guid userId, [FromBody] SetUserGroupsCommand command, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        var (allowed, error) = await _ceilingGuard.CanManageTargetUserAsync(tenantId, actorUserId, userId, cancellationToken);
        if (!allowed) return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = error });

        var targetUser = await _db.Users.FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId && u.DeletedAt == null, cancellationToken);
        if (targetUser == null) return NotFound(new { message = "Usuário não encontrado." });

        if (command.ProfileIds != null)
        {
            var tenantProfiles = await _db.Profiles.Where(p => p.TenantId == tenantId).ToListAsync(cancellationToken);
            var resolvedGuids = new List<Guid>();

            foreach (var rawId in command.ProfileIds)
            {
                if (string.IsNullOrWhiteSpace(rawId)) continue;

                if (Guid.TryParse(rawId, out var g))
                {
                    resolvedGuids.Add(g);
                }
                else
                {
                    var cleanSlug = rawId.Replace("grp-", "").Replace("-", " ").Trim().ToLowerInvariant();
                    var matched = tenantProfiles.FirstOrDefault(p =>
                        p.Name.ToLowerInvariant().Contains(cleanSlug) ||
                        cleanSlug.Contains(p.Name.ToLowerInvariant()));

                    if (matched != null)
                    {
                        resolvedGuids.Add(matched.Id);
                    }
                }
            }

            foreach (var profId in resolvedGuids.Distinct())
            {
                var (pAllowed, pError) = await _ceilingGuard.CanAssignProfileAsync(tenantId, actorUserId, profId, cancellationToken);
                if (!pAllowed) return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = pError });
            }

            var current = await _db.UserProfiles.Where(up => up.TenantId == tenantId && up.UserId == userId).ToListAsync(cancellationToken);
            _db.UserProfiles.RemoveRange(current);

            foreach (var pid in resolvedGuids.Distinct())
            {
                _db.UserProfiles.Add(new UserProfile
                {
                    TenantId = tenantId,
                    UserId = userId,
                    ProfileId = pid,
                    CreatedAt = DateTimeOffset.UtcNow
                });
            }
        }

        targetUser.AuthRevision++;
        targetUser.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _permissionEngine.InvalidateUserCacheAsync(tenantId, userId, cancellationToken);

        return Ok(new { message = "Grupos do usuário atualizados com sucesso." });
    }

    [HttpPost("{userId:guid}/overrides")]
    [RequirePermission(Permissions.Admin.PermissionsManage)]
    public async Task<IActionResult> SetUserOverride(Guid userId, [FromBody] SetUserOverrideCommand command, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        var (allowed, error) = await _ceilingGuard.CanManageTargetUserAsync(tenantId, actorUserId, userId, cancellationToken);
        if (!allowed) return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = error });

        var perm = await _db.Permissions.FirstOrDefaultAsync(p => p.Code == command.PermissionCode && p.IsActive, cancellationToken);
        if (perm == null) return BadRequest(new { message = "Permissão inválida ou inativa." });

        var (grantAllowed, grantError) = await _ceilingGuard.CanGrantPermissionsAsync(tenantId, actorUserId, new[] { perm.Code }, cancellationToken);
        if (!grantAllowed) return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = grantError });

        var existingOverride = await _db.UserPermissionOverrides
            .FirstOrDefaultAsync(o => o.TenantId == tenantId && o.UserId == userId && o.PermissionId == perm.Id, cancellationToken);

        // Tri-State: Se accessMode for 'inherited' ou null -> Deleta o override do banco
        if (string.Equals(command.AccessMode, "inherited", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(command.AccessMode))
        {
            if (existingOverride != null)
            {
                _db.UserPermissionOverrides.Remove(existingOverride);
            }
        }
        else
        {
            var normalizedMode = command.AccessMode.ToLowerInvariant();
            if (normalizedMode != "allow" && normalizedMode != "deny")
            {
                return BadRequest(new { message = "AccessMode deve ser 'allow', 'deny' ou 'inherited'." });
            }

            if (existingOverride != null)
            {
                existingOverride.AccessMode = normalizedMode;
                existingOverride.LimitValue = command.LimitValue;
                existingOverride.LimitPayload = command.LimitPayload;
                existingOverride.Reason = command.Reason;
                existingOverride.UpdatedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                _db.UserPermissionOverrides.Add(new UserPermissionOverride
                {
                    TenantId = tenantId,
                    UserId = userId,
                    PermissionId = perm.Id,
                    AccessMode = normalizedMode,
                    LimitValue = command.LimitValue,
                    LimitPayload = command.LimitPayload,
                    Reason = command.Reason,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                });
            }
        }

        var user = await _db.Users.FirstAsync(u => u.TenantId == tenantId && u.Id == userId, cancellationToken);
        user.AuthRevision++;
        await _db.SaveChangesAsync(cancellationToken);

        await _permissionEngine.InvalidateUserCacheAsync(tenantId, userId, cancellationToken);

        return Ok(new { message = "Exceção individual atualizada com sucesso." });
    }

    [HttpPost("{userId:guid}/overrides/batch")]
    [RequirePermission(Permissions.Admin.PermissionsManage)]
    public async Task<IActionResult> SetUserOverridesBatch(Guid userId, [FromBody] SetUserOverridesBatchCommand command, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        var (allowed, error) = await _ceilingGuard.CanManageTargetUserAsync(tenantId, actorUserId, userId, cancellationToken);
        if (!allowed) return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = error });

        var targetUser = await _db.Users.FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Id == userId && u.DeletedAt == null, cancellationToken);
        if (targetUser == null) return NotFound(new { message = "Usuário não encontrado." });

        if (command.Overrides != null && command.Overrides.Count > 0)
        {
            var permCodes = command.Overrides
                .Where(o => !string.IsNullOrWhiteSpace(o.PermissionCode))
                .Select(o => o.PermissionCode.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var allActivePermissions = await _db.Permissions
                .Where(p => p.IsActive)
                .ToListAsync(cancellationToken);

            // Auto-heal / Seed guard: Garante que as 153 permissões canônicas estejam semeadas no banco
            if (allActivePermissions.Count < PermissionCatalogSeed.AllPermissions.Length ||
                permCodes.Any(c => !allActivePermissions.Any(p => string.Equals(p.Code, c, StringComparison.OrdinalIgnoreCase))))
            {
                var existingPermissionsDict = allActivePermissions.ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);
                var hadNew = false;
                foreach (var cp in PermissionCatalogSeed.AllPermissions)
                {
                    if (!existingPermissionsDict.TryGetValue(cp.Code, out var existing))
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
                    else if (!existing.IsActive)
                    {
                        existing.IsActive = true;
                        hadNew = true;
                    }
                }

                if (hadNew)
                {
                    await _db.SaveChangesAsync(cancellationToken);
                    allActivePermissions = await _db.Permissions
                        .Where(p => p.IsActive)
                        .ToListAsync(cancellationToken);
                }
            }

            var permDict = allActivePermissions
                .Where(p => permCodes.Contains(p.Code, StringComparer.OrdinalIgnoreCase))
                .ToDictionary(p => p.Code, StringComparer.OrdinalIgnoreCase);

            // Validação estrita: Nenhum continue silencioso é tolerado. Falhar a transação se houver chave desconhecida.
            var unresolvableCodes = permCodes
                .Where(code => !permDict.ContainsKey(code))
                .ToList();

            if (unresolvableCodes.Count > 0)
            {
                return BadRequest(new
                {
                    code = "INVALID_PERMISSION_KEYS",
                    message = $"O lote contém {unresolvableCodes.Count} chave(s) de permissão inválida(s) ou inativa(s).",
                    invalidKeys = unresolvableCodes
                });
            }

            var canonicalCodes = permDict.Values.Select(p => p.Code).ToList();
            var (grantAllowed, grantError) = await _ceilingGuard.CanGrantPermissionsAsync(tenantId, actorUserId, canonicalCodes, cancellationToken);
            if (!grantAllowed) return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = grantError });

            var existingOverrides = await _db.UserPermissionOverrides
                .Where(o => o.TenantId == tenantId && o.UserId == userId)
                .ToListAsync(cancellationToken);
            var existingDict = existingOverrides.ToDictionary(o => o.PermissionId);

            foreach (var item in command.Overrides)
            {
                if (string.IsNullOrWhiteSpace(item.PermissionCode)) continue;
                if (!permDict.TryGetValue(item.PermissionCode.Trim(), out var perm)) continue;

                var mode = item.AccessMode?.Trim().ToLowerInvariant();
                var exists = existingDict.TryGetValue(perm.Id, out var currentOverride);

                if (string.IsNullOrWhiteSpace(mode) || mode == "inherited")
                {
                    if (exists && currentOverride != null)
                    {
                        _db.UserPermissionOverrides.Remove(currentOverride);
                    }
                }
                else if (mode == "allow" || mode == "deny")
                {
                    if (exists && currentOverride != null)
                    {
                        currentOverride.AccessMode = mode;
                        currentOverride.LimitValue = item.LimitValue;
                        currentOverride.LimitPayload = item.LimitPayload;
                        currentOverride.Reason = item.Reason;
                        currentOverride.UpdatedAt = DateTimeOffset.UtcNow;
                        currentOverride.UpdatedBy = actorUserId;
                    }
                    else
                    {
                        _db.UserPermissionOverrides.Add(new UserPermissionOverride
                        {
                            TenantId = tenantId,
                            UserId = userId,
                            PermissionId = perm.Id,
                            AccessMode = mode,
                            LimitValue = item.LimitValue,
                            LimitPayload = item.LimitPayload,
                            Reason = item.Reason,
                            CreatedAt = DateTimeOffset.UtcNow,
                            CreatedBy = actorUserId,
                            UpdatedAt = DateTimeOffset.UtcNow,
                            UpdatedBy = actorUserId
                        });
                    }
                }
                else
                {
                    return BadRequest(new
                    {
                        code = "INVALID_ACCESS_MODE",
                        message = $"AccessMode inválido '{item.AccessMode}' para a permissão '{item.PermissionCode}'. Deve ser 'allow', 'deny' ou 'inherited'."
                    });
                }
            }
        }

        targetUser.AuthRevision++;
        targetUser.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        await _permissionEngine.InvalidateUserCacheAsync(tenantId, userId, cancellationToken);

        return Ok(new { message = "Exceções individuais salvas com sucesso." });
    }

    [HttpPut("{userId:guid}/branches")]
    [RequirePermission(Permissions.Admin.UsersManage)]
    public async Task<IActionResult> SetUserBranchAccesses(Guid userId, [FromBody] SetUserBranchesCommand command, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        var (allowed, error) = await _ceilingGuard.CanManageTargetUserAsync(tenantId, actorUserId, userId, cancellationToken);
        if (!allowed) return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = error });

        var existingAccesses = await _db.UserBranchAccesses
            .Where(ba => ba.TenantId == tenantId && ba.UserId == userId)
            .ToListAsync(cancellationToken);

        _db.UserBranchAccesses.RemoveRange(existingAccesses);

        if (command.BranchIds != null && command.BranchIds.Count > 0)
        {
            var validBranches = await _db.Branches
                .Where(b => b.TenantId == tenantId && command.BranchIds.Contains(b.Id))
                .Select(b => b.Id)
                .ToListAsync(cancellationToken);

            foreach (var bid in validBranches)
            {
                _db.UserBranchAccesses.Add(new UserBranchAccess
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    UserId = userId,
                    BranchId = bid,
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = actorUserId
                });
            }
        }

        var targetUser = await _db.Users.FirstAsync(u => u.TenantId == tenantId && u.Id == userId, cancellationToken);
        targetUser.AuthRevision++;
        await _db.SaveChangesAsync(cancellationToken);

        await _permissionEngine.InvalidateUserCacheAsync(tenantId, userId, cancellationToken);

        return Ok(new { message = "Filiais autorizadas do usuário atualizadas com sucesso." });
    }
}

public sealed record SetUserGroupsCommand(List<string> ProfileIds);
public sealed record SetUserOverrideCommand(string PermissionCode, string AccessMode, decimal? LimitValue, string? LimitPayload, string? Reason);
public sealed record SetUserOverridesBatchCommand(List<SetUserOverrideCommand> Overrides);
public sealed record SetUserBranchesCommand(List<Guid> BranchIds);
