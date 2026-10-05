using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Route("api/ecosystem")]
[Authorize]
public sealed class EcosystemController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public EcosystemController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private Guid GetTenantId()
    {
        var tenantClaim = User.FindFirst("tenant_id")?.Value;
        if (string.IsNullOrEmpty(tenantClaim))
            throw new UnauthorizedAccessException();
        return Guid.Parse(tenantClaim);
    }

    // ==========================================
    // 1. API KEYS MANAGEMENT
    // ==========================================

    [HttpGet("keys")]
    public async Task<IActionResult> GetApiKeys(CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var keys = await _dbContext.ApiKeys
            .Where(k => k.TenantId == tenantId && k.RevokedAt == null)
            .ToListAsync(cancellationToken);

        return Ok(keys);
    }

    [HttpPost("keys")]
    public async Task<IActionResult> CreateApiKey([FromBody] CreateApiKeyRequest request, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        // Generate raw key
        var rawKey = $"os_live_{Guid.NewGuid():N}";
        var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey)));

        var apiKey = new ApiKey
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            KeyHash = hash,
            Scopes = string.Join(",", request.Scopes),
            CreatedAt = DateTimeOffset.UtcNow,
            ExpiresAt = request.ExpiresInDays.HasValue ? DateTimeOffset.UtcNow.AddDays(request.ExpiresInDays.Value) : null
        };

        _dbContext.ApiKeys.Add(apiKey);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Return rawKey once
        return Ok(new { apiKey = apiKey, rawKeyValue = rawKey });
    }

    [HttpDelete("keys/{id:guid}")]
    public async Task<IActionResult> RevokeApiKey(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var key = await _dbContext.ApiKeys
            .FirstOrDefaultAsync(k => k.Id == id && k.TenantId == tenantId, cancellationToken);

        if (key == null) return NotFound("Chave não encontrada.");

        key.RevokedAt = DateTimeOffset.UtcNow;
        key.IsActive = false;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Chave revogada com sucesso." });
    }

    // ==========================================
    // 2. WEBHOOKS MANAGEMENT
    // ==========================================

    [HttpGet("webhooks")]
    public async Task<IActionResult> GetWebhooks(CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var subs = await _dbContext.WebhookSubscriptions
            .Where(w => w.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        return Ok(subs);
    }

    [HttpPost("webhooks")]
    public async Task<IActionResult> CreateWebhook([FromBody] CreateWebhookRequest request, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();

        var sub = new WebhookSubscription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            TargetUrl = request.TargetUrl,
            Secret = Guid.NewGuid().ToString("N"),
            SubscribedEvents = string.Join(",", request.Events),
            IsActive = true
        };

        _dbContext.WebhookSubscriptions.Add(sub);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(sub);
    }

    // ==========================================
    // 3. MARKETPLACE APPLICATIONS
    // ==========================================

    [HttpGet("marketplace/apps")]
    public async Task<IActionResult> GetMarketplaceApps(CancellationToken cancellationToken)
    {
        var apps = await _dbContext.MarketplaceApps
            .Where(a => a.IsActive)
            .ToListAsync(cancellationToken);

        return Ok(apps);
    }

    [HttpPost("marketplace/apps/{appId:guid}/install")]
    public async Task<IActionResult> InstallApp(Guid appId, CancellationToken cancellationToken)
    {
        var tenantId = GetTenantId();
        var app = await _dbContext.MarketplaceApps
            .FirstOrDefaultAsync(a => a.Id == appId && a.IsActive, cancellationToken);

        if (app == null) return NotFound("Aplicativo não encontrado.");

        var installation = new InstalledMarketplaceApp
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            MarketplaceAppId = appId,
            InstalledAt = DateTimeOffset.UtcNow,
            InstalledBy = Guid.NewGuid(),
            Status = "installed",
            ScopesGranted = app.GrantTypes
        };

        _dbContext.InstalledMarketplaceApps.Add(installation);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Aplicativo instalado com sucesso.", installation = installation });
    }
}

public sealed class CreateApiKeyRequest
{
    public string Name { get; set; } = string.Empty;
    public List<string> Scopes { get; set; } = [];
    public int? ExpiresInDays { get; set; }
}

public sealed class CreateWebhookRequest
{
    public string TargetUrl { get; set; } = string.Empty;
    public List<string> Events { get; set; } = [];
}
