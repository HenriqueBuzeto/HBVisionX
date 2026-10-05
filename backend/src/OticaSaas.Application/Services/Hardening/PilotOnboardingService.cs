using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Hardening;

public sealed class PilotOnboardingService
{
    private readonly AppDbContext _dbContext;

    public PilotOnboardingService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task OnboardPilotTenantAsync(Guid tenantId, string name, CancellationToken cancellationToken)
    {
        // 1. Ensure Tenant exists
        var tenantExists = await _dbContext.Tenants.AnyAsync(t => t.Id == tenantId, cancellationToken);
        if (!tenantExists)
        {
            var tenant = new Tenant
            {
                Id = tenantId,
                Name = name,
                PilotTenantStatus = "PendingConfiguration",
                CreatedAt = DateTimeOffset.UtcNow
            };
            _dbContext.Tenants.Add(tenant);
        }

        // 2. Initialize default security settings
        var securitySettings = await _dbContext.SecuritySettings
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);
        if (securitySettings == null)
        {
            securitySettings = new SecuritySettings
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                MaxFailedLoginAttempts = 5,
                LockoutDurationMinutes = 15
            };
            _dbContext.SecuritySettings.Add(securitySettings);
        }

        // 3. Initialize default observability settings
        var observabilitySettings = await _dbContext.ObservabilitySettings
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);
        if (observabilitySettings == null)
        {
            observabilitySettings = new ObservabilitySettings
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                MaxDlqCount = 5
            };
            _dbContext.ObservabilitySettings.Add(observabilitySettings);
        }

        // 4. Activate pilot feature flags
        var flagExists = await _dbContext.PilotFeatureFlags
            .AnyAsync(f => f.EnabledForTenant == tenantId && f.FeatureKey == "pilot.beta", cancellationToken);
        if (!flagExists)
        {
            var flag = new PilotFeatureFlag
            {
                Id = Guid.NewGuid(),
                FeatureKey = "pilot.beta",
                IsEnabled = true,
                EnabledForTenant = tenantId,
                EnabledAt = DateTimeOffset.UtcNow,
                Notes = "Onboarded as pilot tenant."
            };
            _dbContext.PilotFeatureFlags.Add(flag);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
