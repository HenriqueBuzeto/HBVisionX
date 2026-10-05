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
[Route("users")]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public UsersController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<object>> List(
        [FromQuery] string? q,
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
                u.Email.ToLower().Contains(searchTerm) ||
                (u.Username != null && u.Username.ToLower().Contains(searchTerm)));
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
    public async Task<ActionResult<User>> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        // Verificar se email já existe
        var emailExists = await _dbContext.Users
            .AnyAsync(u => u.TenantId == tenantId && u.Email == request.Email && u.DeletedAt == null, cancellationToken);

        if (emailExists)
        {
            return BadRequest(new { message = "Email já cadastrado neste tenant." });
        }

        var passwordHash = !string.IsNullOrWhiteSpace(request.PasswordHash)
            ? request.PasswordHash
            : (!string.IsNullOrWhiteSpace(request.Password) ? BCrypt.Net.BCrypt.HashPassword(request.Password) : string.Empty);

        var user = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Email = request.Email,
            Name = request.Name,
            FirstName = request.FirstName,
            LastName = request.LastName,
            SecondaryEmail = request.SecondaryEmail,
            Username = request.Username,
            DisplayName = request.DisplayName,
            Phone = request.Phone,
            Cpf = request.Cpf,
            InternalCode = request.InternalCode,
            AvatarUrl = request.AvatarUrl,
            JobTitle = request.JobTitle,
            Department = request.Department,
            PrimaryBranchId = request.PrimaryBranchId,
            IsPdvUser = request.IsPdvUser ?? false,
            IsBackofficeUser = request.IsBackofficeUser ?? false,
            PasswordHash = passwordHash,
            MustChangePassword = request.MustChangePassword,
            MfaEnabled = request.MfaEnabled,
            PinHash = request.PinHash,
            SupervisorCodeHash = request.SupervisorCodeHash,
            Status = request.Status ?? "active",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<User>> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == id && u.TenantId == tenantId && u.DeletedAt == null, cancellationToken);

        if (user == null)
        {
            return NotFound(new { message = "Usuário não encontrado." });
        }

        // Verificar se email já existe se mudou
        if (request.Email != user.Email)
        {
            var emailExists = await _dbContext.Users
                .AnyAsync(u => u.TenantId == tenantId && u.Email == request.Email && u.Id != id && u.DeletedAt == null, cancellationToken);

            if (emailExists)
            {
                return BadRequest(new { message = "Email já cadastrado neste tenant." });
            }
        }

        user.Email = request.Email;
        user.Name = request.Name;
        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.SecondaryEmail = request.SecondaryEmail;
        user.Username = request.Username;
        user.DisplayName = request.DisplayName;
        user.Phone = request.Phone;
        user.Cpf = request.Cpf;
        user.InternalCode = request.InternalCode;
        user.AvatarUrl = request.AvatarUrl;
        user.JobTitle = request.JobTitle;
        user.Department = request.Department;
        user.PrimaryBranchId = request.PrimaryBranchId;
        user.IsPdvUser = request.IsPdvUser;
        user.IsBackofficeUser = request.IsBackofficeUser;
        user.MustChangePassword = request.MustChangePassword;
        user.MfaEnabled = request.MfaEnabled;
        user.PinHash = request.PinHash;
        user.SupervisorCodeHash = request.SupervisorCodeHash;
        user.Status = request.Status;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(user);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u => u.Id == id && u.TenantId == tenantId && u.DeletedAt == null, cancellationToken);

        if (user == null)
        {
            return NotFound(new { message = "Usuário não encontrado." });
        }

        user.DeletedAt = DateTimeOffset.UtcNow;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }
}

public record CreateUserRequest(
    string Email,
    string? Name,
    string? FirstName,
    string? LastName,
    string? SecondaryEmail,
    string? Username,
    string? DisplayName,
    string? Phone,
    string? Cpf,
    string? InternalCode,
    string? AvatarUrl,
    string? JobTitle,
    string? Department,
    Guid? PrimaryBranchId,
    bool? IsPdvUser,
    bool? IsBackofficeUser,
    string? Password,
    string? PasswordHash,
    bool MustChangePassword,
    bool MfaEnabled,
    string? PinHash,
    string? SupervisorCodeHash,
    string? Status
);

public record UpdateUserRequest(
    string Email,
    string Name,
    string? FirstName,
    string? LastName,
    string? SecondaryEmail,
    string? Username,
    string? DisplayName,
    string? Phone,
    string? Cpf,
    string? InternalCode,
    string? AvatarUrl,
    string? JobTitle,
    string? Department,
    Guid? PrimaryBranchId,
    bool IsPdvUser,
    bool IsBackofficeUser,
    bool MustChangePassword,
    bool MfaEnabled,
    string? PinHash,
    string? SupervisorCodeHash,
    string? Status
);
