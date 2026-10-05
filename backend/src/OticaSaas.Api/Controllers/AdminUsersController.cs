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
[Route("admin/users")]
[Route("api/admin/users")]
public sealed class AdminUsersController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IManagementCeilingGuard _ceilingGuard;
    private readonly IPermissionEngine _permissionEngine;
    private readonly ILogger<AdminUsersController> _logger;

    public AdminUsersController(
        AppDbContext dbContext,
        IManagementCeilingGuard ceilingGuard,
        IPermissionEngine permissionEngine,
        ILogger<AdminUsersController> logger)
    {
        _dbContext = dbContext;
        _ceilingGuard = ceilingGuard;
        _permissionEngine = permissionEngine;
        _logger = logger;
    }

    [HttpGet]
    [RequirePermission(Permissions.Admin.UsersView)]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? q,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.Users
            .AsNoTracking()
            .Where(u => u.TenantId == tenantId && u.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var searchTerm = q.Trim().ToLower();
            query = query.Where(u =>
                u.Name.ToLower().Contains(searchTerm) ||
                u.Email.ToLower().Contains(searchTerm));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(u => u.Status == status);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(u => u.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            items,
            page,
            pageSize,
            total
        });
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(Permissions.Admin.UsersView)]
    public async Task<ActionResult<User>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var user = await _dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id && u.TenantId == tenantId && u.DeletedAt == null, cancellationToken);

        if (user == null)
        {
            return NotFound(new { message = "Usuário não encontrado." });
        }

        return Ok(user);
    }

    [HttpPost]
    [RequirePermission(Permissions.Admin.UsersManage)]
    public async Task<ActionResult<object>> Create(
        [FromBody] CreateUserDto request,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { message = "E-mail é obrigatório." });
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var existing = await _dbContext.Users
            .AnyAsync(u => u.TenantId == tenantId && u.Email.ToLower() == normalizedEmail && u.DeletedAt == null, cancellationToken);

        if (existing)
        {
            return Conflict(new { message = "Já existe um colaborador com este e-mail." });
        }

        var fullName = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            fullName = $"{request.FirstName} {request.LastName}".Trim();
        }
        if (string.IsNullOrWhiteSpace(fullName))
        {
            fullName = request.DisplayName?.Trim() ?? normalizedEmail;
        }

        // Garante que os perfis templates padrões existam para o tenant
        var hasProfiles = await _dbContext.Profiles.AnyAsync(p => p.TenantId == tenantId, cancellationToken);
        if (!hasProfiles)
        {
            await ProfileSeed.SeedTenantProfilesAsync(_dbContext, tenantId, _logger, cancellationToken);
        }

        var assignedProfileIds = (request.ProfileIds != null && request.ProfileIds.Count > 0)
            ? request.ProfileIds.Distinct().ToList()
            : new List<Guid>();

        // Se o usuário não tiver nenhum perfil associado, vincula ao grupo padrão correspondente ao seu cargo (ex: Vendedor)
        if (assignedProfileIds.Count == 0)
        {
            var defaultProfile = await _dbContext.Profiles
                .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Name.ToLower().Contains("vendedor"), cancellationToken)
                ?? await _dbContext.Profiles
                    .FirstOrDefaultAsync(p => p.TenantId == tenantId && p.Name.ToLower() != "diretor", cancellationToken);

            if (defaultProfile != null)
            {
                assignedProfileIds.Add(defaultProfile.Id);
            }
        }

        // Validar que todos os ProfileIds pertencem ao tenant e respeitam o Management Ceiling
        if (assignedProfileIds.Count > 0)
        {
            var tenantProfileIds = await _dbContext.Profiles
                .Where(p => p.TenantId == tenantId && assignedProfileIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);

            if (tenantProfileIds.Count != assignedProfileIds.Count)
            {
                return BadRequest(new { message = "Um ou mais perfis informados são inválidos ou não pertencem ao tenant." });
            }

            foreach (var profileId in assignedProfileIds)
            {
                var (pAllowed, pError) = await _ceilingGuard.CanAssignProfileAsync(tenantId, actorUserId, profileId, cancellationToken);
                if (!pAllowed)
                {
                    return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = pError });
                }
            }
        }

        // Vinculação atômica das filiais autorizadas
        var assignedBranchIds = (request.BranchIds != null && request.BranchIds.Count > 0)
            ? request.BranchIds.Distinct().ToList()
            : new List<Guid>();

        if (request.PrimaryBranchId.HasValue && !assignedBranchIds.Contains(request.PrimaryBranchId.Value))
        {
            assignedBranchIds.Add(request.PrimaryBranchId.Value);
        }

        // Validar que todas as filiais pertencem ao tenant
        if (assignedBranchIds.Count > 0)
        {
            var validBranchCount = await _dbContext.Branches
                .CountAsync(b => b.TenantId == tenantId && assignedBranchIds.Contains(b.Id) && b.DeletedAt == null, cancellationToken);

            if (validBranchCount != assignedBranchIds.Count)
            {
                return BadRequest(new { message = "Uma ou mais filiais informadas são inválidas ou não pertencem ao tenant." });
            }
        }

        if (request.PrimaryBranchId.HasValue)
        {
            var primaryExists = await _dbContext.Branches
                .AnyAsync(b => b.TenantId == tenantId && b.Id == request.PrimaryBranchId.Value && b.DeletedAt == null, cancellationToken);
            if (!primaryExists)
            {
                return BadRequest(new { message = "A filial principal informada é inválida ou não pertence ao tenant." });
            }
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Email = normalizedEmail,
            Name = fullName,
            FirstName = request.FirstName?.Trim(),
            LastName = request.LastName?.Trim(),
            DisplayName = request.DisplayName?.Trim() ?? fullName,
            Username = request.Username?.Trim() ?? normalizedEmail,
            Phone = request.Phone?.Trim(),
            Cpf = request.Cpf?.Trim(),
            InternalCode = request.InternalCode?.Trim(),
            AvatarUrl = request.AvatarUrl?.Trim(),
            JobTitle = request.JobTitle?.Trim() ?? "Vendedor",
            Department = request.Department?.Trim() ?? "Comercial",
            PrimaryBranchId = request.PrimaryBranchId,
            IsPdvUser = request.IsPdvUser ?? true,
            IsBackofficeUser = request.IsBackofficeUser ?? true,
            Status = request.Status?.Trim() ?? "active",
            PasswordHash = !string.IsNullOrWhiteSpace(request.Password) ? BCrypt.Net.BCrypt.HashPassword(request.Password) : string.Empty,
            IsTenantDirector = false, // Diretor NUNCA pode surgir implicitamente no fluxo de criação comum
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            AuthRevision = 1
        };

        var isRelational = _dbContext.Database.IsRelational();
        await using var transaction = isRelational ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            _dbContext.Users.Add(user);

            foreach (var profileId in assignedProfileIds)
            {
                _dbContext.UserProfiles.Add(new UserProfile
                {
                    TenantId = tenantId,
                    UserId = user.Id,
                    ProfileId = profileId,
                    CreatedAt = DateTimeOffset.UtcNow
                });
            }

            foreach (var branchId in assignedBranchIds)
            {
                _dbContext.UserBranchAccesses.Add(new UserBranchAccess
                {
                    TenantId = tenantId,
                    UserId = user.Id,
                    BranchId = branchId,
                    CreatedAt = DateTimeOffset.UtcNow
                });
            }

            _dbContext.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OccurredAt = DateTimeOffset.UtcNow,
                ActorUserId = actorUserId,
                BranchId = request.PrimaryBranchId,
                Action = "user.created",
                EntityType = "User",
                EntityId = user.Id,
                Source = "AdminUsersController.Create",
                Metadata = System.Text.Json.JsonSerializer.Serialize(new
                {
                    user.Email,
                    user.Name,
                    ProfileCount = assignedProfileIds.Count,
                    BranchCount = assignedBranchIds.Count
                })
            });

            await _dbContext.SaveChangesAsync(cancellationToken);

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

        return StatusCode(201, new
        {
            success = true,
            message = "Colaborador cadastrado com sucesso.",
            data = user
        });
    }

    [HttpPatch("{id:guid}")]
    [HttpPut("{id:guid}")]
    [RequirePermission(Permissions.Admin.UsersManage)]
    public async Task<ActionResult<object>> Update(
        Guid id,
        [FromBody] UpdateUserDto request,
        CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var actorUserId = TenantUserResolver.GetUserId(User);

        var (allowed, error) = await _ceilingGuard.CanManageTargetUserAsync(tenantId, actorUserId, id, cancellationToken);
        if (!allowed) return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = error });

        var user = await _dbContext.Users
            .Include(u => u.UserProfiles)
            .FirstOrDefaultAsync(u => u.Id == id && u.TenantId == tenantId && u.DeletedAt == null, cancellationToken);

        if (user == null)
        {
            return NotFound(new { message = "Usuário não encontrado." });
        }

        if (request.ProfileIds != null)
        {
            var distinctProfileIds = request.ProfileIds.Distinct().ToList();
            var tenantProfileIds = await _dbContext.Profiles
                .Where(p => p.TenantId == tenantId && distinctProfileIds.Contains(p.Id))
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);

            if (tenantProfileIds.Count != distinctProfileIds.Count)
            {
                return BadRequest(new { message = "Um ou mais perfis informados são inválidos ou não pertencem ao tenant." });
            }

            foreach (var profileId in distinctProfileIds)
            {
                var (pAllowed, pError) = await _ceilingGuard.CanAssignProfileAsync(tenantId, actorUserId, profileId, cancellationToken);
                if (!pAllowed)
                {
                    return StatusCode(403, new { code = "MANAGEMENT_CEILING_EXCEEDED", message = pError });
                }
            }
        }

        var isRelational = _dbContext.Database.IsRelational();
        await using var transaction = isRelational ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;

        try
        {
            if (!string.IsNullOrWhiteSpace(request.Email))
                user.Email = request.Email.Trim().ToLowerInvariant();

            if (!string.IsNullOrWhiteSpace(request.Name))
                user.Name = request.Name.Trim();
            else if (!string.IsNullOrWhiteSpace(request.DisplayName))
                user.Name = request.DisplayName.Trim();
            else if (!string.IsNullOrWhiteSpace(request.FirstName))
                user.Name = $"{request.FirstName} {request.LastName}".Trim();

            if (request.FirstName != null) user.FirstName = request.FirstName.Trim();
            if (request.LastName != null) user.LastName = request.LastName.Trim();
            if (request.DisplayName != null) user.DisplayName = request.DisplayName.Trim();
            if (request.Username != null) user.Username = request.Username.Trim();
            if (request.Phone != null) user.Phone = request.Phone.Trim();
            if (request.Cpf != null) user.Cpf = request.Cpf.Trim();
            if (request.JobTitle != null) user.JobTitle = request.JobTitle.Trim();
            if (request.Department != null) user.Department = request.Department.Trim();
            if (request.IsPdvUser.HasValue) user.IsPdvUser = request.IsPdvUser.Value;
            if (request.IsBackofficeUser.HasValue) user.IsBackofficeUser = request.IsBackofficeUser.Value;
            if (!string.IsNullOrWhiteSpace(request.Status)) user.Status = request.Status.Trim();
            if (!string.IsNullOrWhiteSpace(request.Password)) user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password.Trim());

            user.UpdatedAt = DateTimeOffset.UtcNow;
            user.AuthRevision++;

            if (request.ProfileIds != null)
            {
                var existingProfiles = _dbContext.UserProfiles.Where(up => up.TenantId == tenantId && up.UserId == id);
                _dbContext.UserProfiles.RemoveRange(existingProfiles);

                foreach (var profileId in request.ProfileIds.Distinct())
                {
                    _dbContext.UserProfiles.Add(new UserProfile
                    {
                        TenantId = tenantId,
                        UserId = id,
                        ProfileId = profileId,
                        CreatedAt = DateTimeOffset.UtcNow
                    });
                }
            }

            _dbContext.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OccurredAt = DateTimeOffset.UtcNow,
                ActorUserId = actorUserId,
                BranchId = user.PrimaryBranchId,
                Action = "user.updated",
                EntityType = "User",
                EntityId = user.Id,
                Source = "AdminUsersController.Update",
                Metadata = System.Text.Json.JsonSerializer.Serialize(new
                {
                    user.Email,
                    user.Name,
                    user.Status
                })
            });

            await _dbContext.SaveChangesAsync(cancellationToken);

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

        await _permissionEngine.InvalidateUserCacheAsync(tenantId, id, cancellationToken);

        return Ok(new
        {
            success = true,
            message = "Usuário atualizado com sucesso.",
            data = user
        });
    }
}

public sealed class CreateUserDto
{
    public string Email { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? DisplayName { get; set; }
    public string? Username { get; set; }
    public string? Phone { get; set; }
    public string? Cpf { get; set; }
    public string? InternalCode { get; set; }
    public string? AvatarUrl { get; set; }
    public string? JobTitle { get; set; }
    public string? Department { get; set; }
    public Guid? PrimaryBranchId { get; set; }
    public bool? IsPdvUser { get; set; }
    public bool? IsBackofficeUser { get; set; }
    public string? Status { get; set; }
    public string? Password { get; set; }
    public List<Guid>? ProfileIds { get; set; }
    public List<Guid>? BranchIds { get; set; }
}

public sealed class UpdateUserDto
{
    public string? Email { get; set; }
    public string? Name { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? DisplayName { get; set; }
    public string? Username { get; set; }
    public string? Phone { get; set; }
    public string? Cpf { get; set; }
    public string? JobTitle { get; set; }
    public string? Department { get; set; }
    public bool? IsPdvUser { get; set; }
    public bool? IsBackofficeUser { get; set; }
    public string? Status { get; set; }
    public string? Password { get; set; }
    public List<Guid>? ProfileIds { get; set; }
}

