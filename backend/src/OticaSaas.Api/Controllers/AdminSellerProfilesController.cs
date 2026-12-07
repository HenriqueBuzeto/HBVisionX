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
[Route("admin/seller-profiles")]
[Route("api/admin/seller-profiles")]
public sealed class AdminSellerProfilesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AdminSellerProfilesController(AppDbContext dbContext)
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

        var query = _dbContext.SellerProfiles
            .AsNoTracking()
            .Include(sp => sp.User)
            .Where(sp => sp.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var searchTerm = q.Trim().ToLower();
            query = query.Where(sp =>
                sp.User.Name.ToLower().Contains(searchTerm) ||
                sp.User.Email.ToLower().Contains(searchTerm));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(sp => sp.User.Name)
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
    public async Task<ActionResult<SellerProfile>> Get(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var sellerProfile = await _dbContext.SellerProfiles
            .AsNoTracking()
            .Include(sp => sp.User)
            .FirstOrDefaultAsync(sp => sp.Id == id && sp.TenantId == tenantId, cancellationToken);

        if (sellerProfile == null)
        {
            return NotFound(new { message = "Perfil de vendedor não encontrado." });
        }

        return Ok(sellerProfile);
    }

    [HttpPost]
    public async Task<ActionResult<SellerProfile>> Create([FromBody] CreateSellerProfileRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        // Verificar se já existe perfil para este usuário
        var existingProfile = await _dbContext.SellerProfiles
            .AnyAsync(sp => sp.TenantId == tenantId && sp.UserId == request.UserId, cancellationToken);

        if (existingProfile)
        {
            return BadRequest(new { message = "Perfil de vendedor já existe para este usuário." });
        }

        var sellerProfile = new SellerProfile
        {
            TenantId = tenantId,
            UserId = request.UserId,
            CommissionPercent = request.CommissionPercent,
            MonthlyGoalAmount = request.MonthlyGoalAmount,
            Notes = request.Notes,
            Role = request.Role,
            SupervisorId = request.SupervisorId,
            Status = request.Status ?? "active",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.SellerProfiles.Add(sellerProfile);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = sellerProfile.Id }, sellerProfile);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SellerProfile>> Update(Guid id, [FromBody] UpdateSellerProfileRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var sellerProfile = await _dbContext.SellerProfiles
            .FirstOrDefaultAsync(sp => sp.Id == id && sp.TenantId == tenantId, cancellationToken);

        if (sellerProfile == null)
        {
            return NotFound(new { message = "Perfil de vendedor não encontrado." });
        }

        sellerProfile.CommissionPercent = request.CommissionPercent;
        sellerProfile.MonthlyGoalAmount = request.MonthlyGoalAmount;
        sellerProfile.Notes = request.Notes;
        sellerProfile.Role = request.Role;
        sellerProfile.SupervisorId = request.SupervisorId;
        sellerProfile.Status = request.Status;
        sellerProfile.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(sellerProfile);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var sellerProfile = await _dbContext.SellerProfiles
            .FirstOrDefaultAsync(sp => sp.Id == id && sp.TenantId == tenantId, cancellationToken);

        if (sellerProfile == null)
        {
            return NotFound(new { message = "Perfil de vendedor não encontrado." });
        }

        _dbContext.SellerProfiles.Remove(sellerProfile);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }
}

public record CreateSellerProfileRequest(Guid UserId, decimal CommissionPercent, decimal MonthlyGoalAmount, string? Notes, string? Role, Guid? SupervisorId, string? Status);
public record UpdateSellerProfileRequest(decimal CommissionPercent, decimal MonthlyGoalAmount, string? Notes, string? Role, Guid? SupervisorId, string? Status);
