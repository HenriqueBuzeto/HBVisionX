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
[Route("crm")]
public sealed class CrmController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public CrmController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var totalConversations = await _dbContext.CrmConversations
            .AsNoTracking()
            .Where(cc => cc.TenantId == tenantId)
            .CountAsync(cancellationToken);

        var openConversations = await _dbContext.CrmConversations
            .AsNoTracking()
            .Where(cc => cc.TenantId == tenantId && cc.Status == "open")
            .CountAsync(cancellationToken);

        var totalCampaigns = await _dbContext.CrmCampaigns
            .AsNoTracking()
            .Where(cc => cc.TenantId == tenantId)
            .CountAsync(cancellationToken);

        var activeCampaigns = await _dbContext.CrmCampaigns
            .AsNoTracking()
            .Where(cc => cc.TenantId == tenantId && cc.Status == "active")
            .CountAsync(cancellationToken);

        var totalSegments = await _dbContext.CrmCustomerSegments
            .AsNoTracking()
            .Where(cs => cs.TenantId == tenantId && cs.DeletedAt == null)
            .CountAsync(cancellationToken);

        return Ok(new
        {
            totalConversations,
            openConversations,
            totalCampaigns,
            activeCampaigns,
            totalSegments
        });
    }

    [HttpGet("conversations")]
    public async Task<ActionResult<object>> ListConversations(
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 ? 20 : pageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var query = _dbContext.CrmConversations
            .AsNoTracking()
            .Include(cc => cc.Customer)
            .Include(cc => cc.AssignedToUser)
            .Where(cc => cc.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(cc => cc.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(priority))
        {
            query = query.Where(cc => cc.Priority == priority);
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(cc => cc.LastActivityAt)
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

    [HttpGet("campaigns")]
    public async Task<ActionResult<List<CrmCampaign>>> ListCampaigns(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var campaigns = await _dbContext.CrmCampaigns
            .AsNoTracking()
            .Where(cc => cc.TenantId == tenantId)
            .OrderByDescending(cc => cc.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(campaigns);
    }

    [HttpGet("segments")]
    public async Task<ActionResult<List<CrmCustomerSegment>>> ListSegments(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var segments = await _dbContext.CrmCustomerSegments
            .AsNoTracking()
            .Where(cs => cs.TenantId == tenantId && cs.DeletedAt == null)
            .OrderByDescending(cs => cs.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(segments);
    }
}
