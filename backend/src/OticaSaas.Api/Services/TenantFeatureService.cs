using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class TenantFeatureService
{
    private readonly AppDbContext _dbContext;

    public TenantFeatureService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<TenantFeatures?> GetOrCreateAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var features = await _dbContext.TenantFeatures
            .FirstOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);

        if (features is null)
        {
            features = new TenantFeatures
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CrmAiEnabled = false,
                CrmAutomationEnabled = false,
                CrmWhatsappEnabled = false,
                CrmAgentEnabled = false,
                AllowedStartTime = "09:00",
                AllowedEndTime = "18:00",
                AllowSunday = false,
                AllowHolidays = false,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _dbContext.TenantFeatures.Add(features);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return features;
    }

    public async Task<bool> IsCrmAiEnabledAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var features = await GetOrCreateAsync(tenantId, cancellationToken);
        return features?.CrmAiEnabled ?? false;
    }

    public async Task<bool> IsCrmAutomationEnabledAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var features = await GetOrCreateAsync(tenantId, cancellationToken);
        return features?.CrmAutomationEnabled ?? false;
    }

    public async Task<bool> IsCrmWhatsappEnabledAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var features = await GetOrCreateAsync(tenantId, cancellationToken);
        return features?.CrmWhatsappEnabled ?? false;
    }

    public async Task<bool> IsCrmAgentEnabledAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var features = await GetOrCreateAsync(tenantId, cancellationToken);
        return features?.CrmAgentEnabled ?? false;
    }

    public async Task<bool> IsFiscalEnabledAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var features = await GetOrCreateAsync(tenantId, cancellationToken);
        return features?.FiscalEnabled ?? false;
    }

    public async Task UpdateFeatureAsync(Guid tenantId, string feature, bool enabled, Guid userId, CancellationToken cancellationToken = default)
    {
        var features = await GetOrCreateAsync(tenantId, cancellationToken);
        if (features is null)
            throw new InvalidOperationException("Features not found for tenant");

        switch (feature.ToLowerInvariant())
        {
            case "crm_ai_enabled":
                features.CrmAiEnabled = enabled;
                break;
            case "crm_automation_enabled":
                features.CrmAutomationEnabled = enabled;
                break;
            case "crm_whatsapp_enabled":
                features.CrmWhatsappEnabled = enabled;
                break;
            case "crm_agent_enabled":
                features.CrmAgentEnabled = enabled;
                break;
            default:
                throw new ArgumentException($"Unknown feature: {feature}");
        }

        features.UpdatedAt = DateTimeOffset.UtcNow;
        features.UpdatedBy = userId;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
