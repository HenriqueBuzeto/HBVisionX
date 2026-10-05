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
[Route("api/v1/admin/enterprise-groups")]
public sealed class EnterpriseAdminGroupsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPermissionEngine _permissionEngine;
    private readonly IManagementCeilingGuard _ceilingGuard;
    private readonly ILogger<EnterpriseAdminGroupsController> _logger;

    public EnterpriseAdminGroupsController(
        AppDbContext db,
        IPermissionEngine permissionEngine,
        IManagementCeilingGuard ceilingGuard,
        ILogger<EnterpriseAdminGroupsController> logger)
    {
        _db = db;
        _permissionEngine = permissionEngine;
        _ceilingGuard = ceilingGuard;
        _logger = logger;
    }

    [HttpGet]
    [RequirePermission(Permissions.Admin.GroupsView)]
    public async Task<IActionResult> ListGroups(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        // Auto-heal / Seed & sincronização de grupos padrão e permissões faltantes
        await ProfileSeed.SeedTenantProfilesAsync(_db, tenantId, _logger, cancellationToken);

        var groups = await _db.Profiles
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .OrderByDescending(p => p.HierarchyLevel)
            .ThenBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Description,
                p.Status,
                p.IsSystem,
                p.HierarchyLevel,
                p.GroupRevision,
                p.Version,
                UserCount = _db.UserProfiles.Count(up => up.TenantId == tenantId && up.ProfileId == p.Id),
                PermissionCount = _db.ProfilePermissions.Count(pp => pp.TenantId == tenantId && pp.ProfileId == p.Id && pp.AccessMode == "allow"),
                p.UpdatedAt,
                p.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(new { data = groups });
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Admin.GroupsView)]
    public async Task<IActionResult> GetGroup(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var group = await _db.Profiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == id, cancellationToken);

        if (group == null) return NotFound(new { message = "Grupo não encontrado." });

        var permissions = await _db.ProfilePermissions
            .AsNoTracking()
            .Include(pp => pp.Permission)
            .Where(pp => pp.TenantId == tenantId && pp.ProfileId == id)
            .Select(pp => new
            {
                pp.PermissionId,
                pp.Permission.Code,
                pp.Permission.DisplayName,
                pp.Permission.Module,
                pp.Permission.RiskLevel,
                pp.AccessMode,
                pp.LimitValue,
                pp.LimitPayload
            })
            .ToListAsync(cancellationToken);

        var members = await _db.UserProfiles
            .AsNoTracking()
            .Include(up => up.User)
            .Where(up => up.TenantId == tenantId && up.ProfileId == id && up.User.DeletedAt == null)
            .Select(up => new
            {
                up.User.Id,
                up.User.Name,
                up.User.Email,
                up.User.Status,
                up.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            data = new
            {
                group.Id,
                group.Name,
                group.Description,
                group.Status,
                group.IsSystem,
                group.HierarchyLevel,
                group.Version,
                group.GroupRevision,
                Permissions = permissions,
                Members = members,
                group.CreatedAt,
                group.UpdatedAt
            }
        });
    }

    [HttpPost]
    [RequirePermission(Permissions.Admin.GroupsManage)]
    public async Task<IActionResult> CreateGroup([FromBody] CreateGroupCommand request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Nome do grupo é obrigatório." });
        }

        var normalizedName = request.Name.Trim();
        var nameExists = await _db.Profiles.AnyAsync(p => p.TenantId == tenantId && p.Name.ToLower() == normalizedName.ToLower(), cancellationToken);
        if (nameExists)
        {
            return Conflict(new { message = "Já existe um grupo com este nome." });
        }

        // Validação de Management Ceiling se permissões iniciais forem fornecidas
        var requestedPermCodes = request.Permissions != null && request.Permissions.Count > 0
            ? request.Permissions.Select(p => p.PermissionCode).Distinct().ToList()
            : new List<string>();

        if (requestedPermCodes.Count > 0)
        {
            var (allowed, errorReason) = await _ceilingGuard.CanGrantPermissionsAsync(tenantId, actorUserId, requestedPermCodes, cancellationToken);
            if (!allowed)
            {
                return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = errorReason });
            }

            var permSet = requestedPermCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (permSet.Contains(Permissions.Sales.Cancel) && !permSet.Contains(Permissions.Sales.View))
            {
                return StatusCode(422, new
                {
                    code = "PERMISSION_DEPENDENCY_MISSING",
                    message = "A permissão 'sales.cancel' requer obrigatoriamente a inclusão de 'sales.view'.",
                    permission = Permissions.Sales.Cancel,
                    requiredPermission = Permissions.Sales.View
                });
            }
        }

        var profile = new Profile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = normalizedName,
            Description = request.Description?.Trim(),
            Status = request.Status ?? "active",
            IsSystem = false,
            HierarchyLevel = request.HierarchyLevel > 0 ? request.HierarchyLevel : 10,
            GroupRevision = 1,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var isRelational = _db.Database.IsRelational();
        await using var transaction = isRelational ? await _db.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            _db.Profiles.Add(profile);

            if (request.Permissions != null && request.Permissions.Count > 0)
            {
                var dbPermissions = await _db.Permissions
                    .Where(p => requestedPermCodes.Contains(p.Code))
                    .ToDictionaryAsync(p => p.Code, cancellationToken);

                foreach (var reqPerm in request.Permissions)
                {
                    if (dbPermissions.TryGetValue(reqPerm.PermissionCode, out var permEntity))
                    {
                        _db.ProfilePermissions.Add(new ProfilePermission
                        {
                            TenantId = tenantId,
                            ProfileId = profile.Id,
                            PermissionId = permEntity.Id,
                            AccessMode = reqPerm.AccessMode ?? "allow",
                            LimitValue = reqPerm.LimitValue,
                            LimitPayload = reqPerm.LimitPayload
                        });
                    }
                }
            }

            _db.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OccurredAt = DateTimeOffset.UtcNow,
                ActorUserId = actorUserId,
                Action = "group.created",
                EntityType = "Profile",
                EntityId = profile.Id,
                Source = "EnterpriseAdminGroupsController.CreateGroup",
                Metadata = System.Text.Json.JsonSerializer.Serialize(new
                {
                    profile.Name,
                    PermissionCount = requestedPermCodes.Count
                })
            });

            await _db.SaveChangesAsync(cancellationToken);

            if (transaction != null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            throw;
        }

        return CreatedAtAction(nameof(GetGroup), new { id = profile.Id }, new
        {
            data = new
            {
                profile.Id,
                profile.Name,
                profile.Description,
                profile.Status,
                profile.IsSystem,
                profile.HierarchyLevel,
                profile.GroupRevision,
                profile.Version,
                profile.CreatedAt,
                profile.UpdatedAt
            }
        });
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(Permissions.Admin.GroupsManage)]
    public async Task<IActionResult> UpdateGroup(Guid id, [FromBody] UpdateGroupCommand request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        var profile = await _db.Profiles.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == id, cancellationToken);
        if (profile == null) return NotFound(new { message = "Grupo não encontrado." });

        // Concurrency Check (Profile.Version)
        if (request.ExpectedVersion.HasValue && profile.Version != request.ExpectedVersion.Value)
        {
            return StatusCode(409, new
            {
                code = "SECURITY_CONFIGURATION_CONFLICT",
                message = "Este grupo foi alterado por outro usuário ou sessão. Atualize a página antes de salvar.",
                currentVersion = profile.Version
            });
        }

        // Validação de Management Ceiling para as permissões informadas
        if (request.Permissions != null && request.Permissions.Count > 0)
        {
            var requestedPermCodes = request.Permissions.Select(p => p.PermissionCode).ToList();
            var (allowed, errorReason) = await _ceilingGuard.CanGrantPermissionsAsync(tenantId, actorUserId, requestedPermCodes, cancellationToken);
            if (!allowed)
            {
                return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = errorReason });
            }

            // Dependências de Permissão (ex: sales.cancel exige sales.view)
            var permSet = requestedPermCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (permSet.Contains(Permissions.Sales.Cancel) && !permSet.Contains(Permissions.Sales.View))
            {
                return StatusCode(422, new
                {
                    code = "PERMISSION_DEPENDENCY_MISSING",
                    message = "A permissão 'sales.cancel' requer obrigatoriamente a inclusão de 'sales.view'.",
                    permission = Permissions.Sales.Cancel,
                    requiredPermission = Permissions.Sales.View
                });
            }
        }

        var isRelational = _db.Database.IsRelational();
        await using var transaction = isRelational ? await _db.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            if (request.Permissions != null)
            {
                var existingPerms = await _db.ProfilePermissions.Where(pp => pp.TenantId == tenantId && pp.ProfileId == id).ToListAsync(cancellationToken);
                _db.ProfilePermissions.RemoveRange(existingPerms);

                if (request.Permissions.Count > 0)
                {
                    var requestedPermCodes = request.Permissions.Select(p => p.PermissionCode).Distinct().ToList();
                    var dbPermissions = await _db.Permissions.Where(p => requestedPermCodes.Contains(p.Code)).ToDictionaryAsync(p => p.Code, cancellationToken);

                    foreach (var reqPerm in request.Permissions)
                    {
                        if (dbPermissions.TryGetValue(reqPerm.PermissionCode, out var permEntity))
                        {
                            _db.ProfilePermissions.Add(new ProfilePermission
                            {
                                TenantId = tenantId,
                                ProfileId = id,
                                PermissionId = permEntity.Id,
                                AccessMode = reqPerm.AccessMode ?? "allow",
                                LimitValue = reqPerm.LimitValue,
                                LimitPayload = reqPerm.LimitPayload
                            });
                        }
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(request.Name)) profile.Name = request.Name.Trim();
            if (request.Description != null) profile.Description = request.Description.Trim();
            if (request.Status != null) profile.Status = request.Status;
            if (request.HierarchyLevel.HasValue && request.HierarchyLevel > 0) profile.HierarchyLevel = request.HierarchyLevel.Value;

            profile.GroupRevision++;
            profile.Version++;
            profile.UpdatedAt = DateTimeOffset.UtcNow;

            _db.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OccurredAt = DateTimeOffset.UtcNow,
                ActorUserId = actorUserId,
                Action = "group.updated",
                EntityType = "Profile",
                EntityId = profile.Id,
                Source = "EnterpriseAdminGroupsController.UpdateGroup",
                Metadata = System.Text.Json.JsonSerializer.Serialize(new
                {
                    profile.Name,
                    profile.Version,
                    profile.GroupRevision
                })
            });

            await _db.SaveChangesAsync(cancellationToken);

            if (transaction != null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            throw;
        }

        // Invalidação O(1) de cache para todos os membros
        await _permissionEngine.InvalidateProfileCacheAsync(tenantId, id, cancellationToken);

        return Ok(new
        {
            data = new
            {
                profile.Id,
                profile.Name,
                profile.Description,
                profile.Status,
                profile.IsSystem,
                profile.HierarchyLevel,
                profile.GroupRevision,
                profile.Version,
                profile.CreatedAt,
                profile.UpdatedAt
            },
            message = "Grupo atualizado com sucesso."
        });
    }

    [HttpPost("{id:guid}/duplicate")]
    [RequirePermission(Permissions.Admin.GroupsManage)]
    public async Task<IActionResult> DuplicateGroup(Guid id, [FromBody] DuplicateGroupCommand request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        var original = await _db.Profiles
            .Include(p => p.ProfilePermissions)
            .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == id, cancellationToken);

        if (original == null) return NotFound(new { message = "Grupo original não encontrado." });

        var newProfile = new Profile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = !string.IsNullOrWhiteSpace(request.NewName) ? request.NewName.Trim() : $"{original.Name} (Cópia)",
            Description = original.Description,
            Status = "active",
            IsSystem = false,
            HierarchyLevel = original.HierarchyLevel,
            GroupRevision = 1,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var isRelational = _db.Database.IsRelational();
        await using var transaction = isRelational ? await _db.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            _db.Profiles.Add(newProfile);

            foreach (var pp in original.ProfilePermissions)
            {
                _db.ProfilePermissions.Add(new ProfilePermission
                {
                    TenantId = tenantId,
                    ProfileId = newProfile.Id,
                    PermissionId = pp.PermissionId,
                    AccessMode = pp.AccessMode,
                    LimitValue = pp.LimitValue,
                    LimitPayload = pp.LimitPayload
                });
            }

            _db.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OccurredAt = DateTimeOffset.UtcNow,
                ActorUserId = actorUserId,
                Action = "group.duplicated",
                EntityType = "Profile",
                EntityId = newProfile.Id,
                Source = "EnterpriseAdminGroupsController.DuplicateGroup",
                Metadata = System.Text.Json.JsonSerializer.Serialize(new
                {
                    OriginalProfileId = id,
                    NewProfileName = newProfile.Name
                })
            });

            await _db.SaveChangesAsync(cancellationToken);

            if (transaction != null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }
            throw;
        }

        return CreatedAtAction(nameof(GetGroup), new { id = newProfile.Id }, new
        {
            data = new
            {
                newProfile.Id,
                newProfile.Name,
                newProfile.Description,
                newProfile.Status,
                newProfile.IsSystem,
                newProfile.HierarchyLevel,
                newProfile.GroupRevision,
                newProfile.Version,
                newProfile.CreatedAt,
                newProfile.UpdatedAt
            }
        });
    }

    [HttpPost("{id:guid}/reset-defaults")]
    [RequirePermission(Permissions.Admin.GroupsManage)]
    public async Task<IActionResult> ResetGroupDefaults(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var profile = await _db.Profiles.FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Id == id, cancellationToken);
        if (profile == null) return NotFound(new { message = "Grupo não encontrado." });

        await ProfileSeed.ResetProfileToTemplateDefaultsAsync(_db, tenantId, id, _logger, cancellationToken);
        await _permissionEngine.InvalidateProfileCacheAsync(tenantId, id, cancellationToken);

        return Ok(new { message = $"Permissões do grupo '{profile.Name}' restauradas com sucesso para os padrões oficiais." });
    }

    [HttpPost("sync-defaults")]
    [RequirePermission(Permissions.Admin.GroupsManage)]
    public async Task<IActionResult> SyncAllDefaults(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        await ProfileSeed.SeedTenantProfilesAsync(_db, tenantId, _logger, cancellationToken);

        var groupIds = await _db.Profiles.Where(p => p.TenantId == tenantId).Select(p => p.Id).ToListAsync(cancellationToken);
        foreach (var gid in groupIds)
        {
            await _permissionEngine.InvalidateProfileCacheAsync(tenantId, gid, cancellationToken);
        }

        return Ok(new { message = "Todos os grupos padrão e suas permissões foram sincronizados com sucesso." });
    }
}

public sealed record CreateGroupCommand(
    string Name,
    string? Description,
    string? Status,
    int HierarchyLevel = 10,
    List<UpdateGroupPermissionItem>? Permissions = null
);
public sealed record UpdateGroupPermissionItem(string PermissionCode, string? AccessMode, decimal? LimitValue, string? LimitPayload);
public sealed record UpdateGroupCommand(
    string? Name,
    string? Description,
    string? Status,
    int? HierarchyLevel,
    long? ExpectedVersion,
    List<UpdateGroupPermissionItem>? Permissions
);
public sealed record DuplicateGroupCommand(string? NewName);
