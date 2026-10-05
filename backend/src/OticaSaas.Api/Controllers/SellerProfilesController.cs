using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Security;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/seller-profiles")]
[Authorize]
public class SellerProfilesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public SellerProfilesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet("available")]
    public async Task<IActionResult> GetAvailableSellers(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var sellers = await _dbContext.SellerProfiles
            .Include(sp => sp.User)
            .Where(sp => sp.TenantId == tenantId)
            .Select(sp => new
            {
                Id = sp.UserId,
                SellerProfileId = sp.Id,
                Name = sp.User != null ? sp.User.Name : "Desconhecido",
                Status = "active"
            })
            .OrderBy(sp => sp.Name)
            .ToListAsync(cancellationToken);

        // Map to what SellerSelect.tsx expects: id (UserId), userId (UserId), name, status
        var mapped = sellers.Select(s => new
        {
            id = s.Id,
            userId = s.Id,
            sellerProfileId = s.SellerProfileId,
            name = s.Name,
            status = s.Status
        });

        return Ok(new { items = mapped });
    }
}
