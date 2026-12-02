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
[Route("company-profile")]
public sealed class CompanyProfileController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public CompanyProfileController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<Tenant>> Get(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var tenant = await _dbContext.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        if (tenant == null)
        {
            return NotFound(new { message = "Perfil da empresa não encontrado." });
        }

        return Ok(tenant);
    }

    [HttpPut]
    [RequirePermission(Permissions.Admin.CompanyManage)]
    public async Task<ActionResult<Tenant>> Update([FromBody] UpdateCompanyProfileRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var tenant = await _dbContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        if (tenant == null)
        {
            return NotFound(new { message = "Perfil da empresa não encontrado." });
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            tenant.Name = request.Name;
        }

        if (!string.IsNullOrWhiteSpace(request.CnpjRoot))
        {
            tenant.CnpjRoot = request.CnpjRoot;
        }

        if (!string.IsNullOrWhiteSpace(request.BillingEmail))
        {
            tenant.BillingEmail = request.BillingEmail;
        }

        if (!string.IsNullOrWhiteSpace(request.DomainSlug))
        {
            tenant.DomainSlug = request.DomainSlug;
        }

        tenant.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(tenant);
    }
}

public record UpdateCompanyProfileRequest(
    string? Name,
    string? CnpjRoot,
    string? BillingEmail,
    string? DomainSlug
);
