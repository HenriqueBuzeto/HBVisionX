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
[Route("fiscal/dashboard")]
public sealed class FiscalDashboardController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalDashboardController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var totalDocuments = await _dbContext.FiscalDocuments
            .AsNoTracking()
            .Include(fd => fd.Branch)
            .Where(fd => fd.Branch.TenantId == tenantId)
            .CountAsync(cancellationToken);

        var authorizedDocuments = await _dbContext.FiscalDocuments
            .AsNoTracking()
            .Include(fd => fd.Branch)
            .Where(fd => fd.Branch.TenantId == tenantId && fd.Status == "authorized")
            .CountAsync(cancellationToken);

        var pendingDocuments = await _dbContext.FiscalDocuments
            .AsNoTracking()
            .Include(fd => fd.Branch)
            .Where(fd => fd.Branch.TenantId == tenantId && fd.Status == "pending")
            .CountAsync(cancellationToken);

        var errorDocuments = await _dbContext.FiscalDocuments
            .AsNoTracking()
            .Include(fd => fd.Branch)
            .Where(fd => fd.Branch.TenantId == tenantId && fd.Status == "error")
            .CountAsync(cancellationToken);

        var recentDocuments = await _dbContext.FiscalDocuments
            .AsNoTracking()
            .Include(fd => fd.Branch)
            .Where(fd => fd.Branch.TenantId == tenantId)
            .OrderByDescending(fd => fd.CreatedAt)
            .Take(10)
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            totalDocuments,
            authorizedDocuments,
            pendingDocuments,
            errorDocuments,
            recentDocuments
        });
    }
}
