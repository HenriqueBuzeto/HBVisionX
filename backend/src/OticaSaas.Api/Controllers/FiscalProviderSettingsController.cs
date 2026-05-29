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
[Route("fiscal/provider-settings")]
public sealed class FiscalProviderSettingsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public FiscalProviderSettingsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<FiscalProviderSettings>> Get(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var settings = await _dbContext.FiscalProviderSettings
            .AsNoTracking()
            .Include(fps => fps.Branch)
            .FirstOrDefaultAsync(fps => fps.Branch.TenantId == tenantId, cancellationToken);

        if (settings == null)
        {
            return NotFound(new { message = "Configurações do provedor fiscal não encontradas." });
        }

        return Ok(settings);
    }

    [HttpPut]
    public async Task<ActionResult<FiscalProviderSettings>> Update([FromBody] UpdateFiscalProviderSettingsRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var settings = await _dbContext.FiscalProviderSettings
            .Include(fps => fps.Branch)
            .FirstOrDefaultAsync(fps => fps.Branch.TenantId == tenantId, cancellationToken);

        if (settings == null)
        {
            return NotFound(new { message = "Configurações do provedor fiscal não encontradas." });
        }

        settings.ProviderType = request.ProviderType;
        settings.ApiKey = request.ApiKey;
        settings.BaseUrl = request.BaseUrl;
        settings.Environment = request.Environment;
        settings.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(settings);
    }
}

public record UpdateFiscalProviderSettingsRequest(string ProviderType, string? ApiKey, string? BaseUrl, string Environment = "homologation");
