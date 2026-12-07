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
[Route("admin/security-policies")]
[Route("api/admin/security-policies")]
public sealed class AdminSecurityPoliciesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AdminSecurityPoliciesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [RequirePermission(Permissions.Admin.PermissionsView)]
    public async Task<ActionResult<List<SecurityPolicy>>> List(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var policies = await _dbContext.SecurityPolicies
            .AsNoTracking()
            .Where(sp => sp.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        return Ok(policies);
    }

    [HttpPut]
    [RequirePermission(Permissions.Admin.PermissionsManage)]
    public async Task<ActionResult<SecurityPolicy>> Update([FromBody] UpdateSecurityPolicyRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var policy = await _dbContext.SecurityPolicies
            .FirstOrDefaultAsync(sp => sp.TenantId == tenantId, cancellationToken);

        if (policy == null)
        {
            return NotFound(new { message = "Política de segurança não encontrada." });
        }

        policy.PasswordMinLength = request.PasswordMinLength;
        policy.PasswordRequireUpper = request.PasswordRequireUpper;
        policy.PasswordRequireLower = request.PasswordRequireLower;
        policy.PasswordRequireDigit = request.PasswordRequireDigit;
        policy.PasswordRequireSpecial = request.PasswordRequireSpecial;
        policy.PasswordExpiryDays = request.PasswordExpiryDays;
        policy.LockoutAttempts = request.LockoutAttempts;
        policy.SessionIdleMinutes = request.SessionIdleMinutes;
        policy.MfaRequired = request.MfaRequired;
        policy.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(policy);
    }

    [HttpDelete]
    [RequirePermission(Permissions.Admin.PermissionsManage)]
    public async Task<ActionResult> Delete(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var policy = await _dbContext.SecurityPolicies
            .FirstOrDefaultAsync(sp => sp.TenantId == tenantId, cancellationToken);

        if (policy == null)
        {
            return NotFound(new { message = "Política de segurança não encontrada." });
        }

        _dbContext.SecurityPolicies.Remove(policy);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { success = true });
    }
}

public record CreateSecurityPolicyRequest(
    int PasswordMinLength = 8,
    bool PasswordRequireUpper = true,
    bool PasswordRequireLower = true,
    bool PasswordRequireDigit = true,
    bool PasswordRequireSpecial = true,
    int? PasswordExpiryDays = null,
    int LockoutAttempts = 10,
    int? SessionIdleMinutes = null,
    bool MfaRequired = false
);

public record UpdateSecurityPolicyRequest(
    int PasswordMinLength = 8,
    bool PasswordRequireUpper = true,
    bool PasswordRequireLower = true,
    bool PasswordRequireDigit = true,
    bool PasswordRequireSpecial = true,
    int? PasswordExpiryDays = null,
    int LockoutAttempts = 10,
    int? SessionIdleMinutes = null,
    bool MfaRequired = false
);
