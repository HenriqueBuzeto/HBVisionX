using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services;

public enum ConsentType
{
    Whatsapp,
    Email,
    Sms,
    Marketing,
    Portal
}

public sealed class CustomerConsentService
{
    private readonly AppDbContext _dbContext;

    public CustomerConsentService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private async Task<bool> IsCustomerAnonymizedAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken)
    {
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == customerId && c.TenantId == tenantId, cancellationToken);
        return customer != null && customer.IsAnonymized;
    }

    private async Task<bool> CheckConsentAsync(Guid tenantId, Guid customerId, Func<CustomerConsent, bool> selector, CancellationToken cancellationToken)
    {
        if (await IsCustomerAnonymizedAsync(tenantId, customerId, cancellationToken))
            return false;

        var consent = await _dbContext.CustomerConsents
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.CustomerId == customerId, cancellationToken);

        if (consent == null || consent.OptOutGeneral)
            return false;

        return selector(consent);
    }

    public Task<bool> CanSendWhatsappAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
        => CheckConsentAsync(tenantId, customerId, c => c.AcceptsWhatsapp, cancellationToken);

    public Task<bool> CanSendEmailAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
        => CheckConsentAsync(tenantId, customerId, c => c.AcceptsEmail, cancellationToken);

    public Task<bool> CanSendSmsAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
        => CheckConsentAsync(tenantId, customerId, c => c.AcceptsSms, cancellationToken);

    public Task<bool> CanSendMarketingAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
        => CheckConsentAsync(tenantId, customerId, c => c.AcceptsMarketing, cancellationToken);

    public Task<bool> CanSendPostSaleTransactionalAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
        => CheckConsentAsync(tenantId, customerId, c => c.AcceptsPostSaleTransactional, cancellationToken);

    public async Task UpdateConsentAsync(
        Guid tenantId, 
        Guid customerId, 
        string channel, 
        bool accepted, 
        string source, 
        string? ipAddress = null, 
        string? userAgent = null, 
        string? changeReason = null, 
        Guid? changedByUserId = null,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<ConsentType>(channel, true, out var type))
        {
            // Fallback mappings for legacy strings
            type = channel.ToLowerInvariant() switch
            {
                "whatsapp" => ConsentType.Whatsapp,
                "email" => ConsentType.Email,
                "sms" => ConsentType.Sms,
                "marketing" => ConsentType.Marketing,
                "pos_venda" or "pos_venda_transactional" or "portal" => ConsentType.Portal,
                _ => throw new ArgumentException($"Unknown channel: {channel}")
            };
        }

        var consent = await _dbContext.CustomerConsents
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.CustomerId == customerId, cancellationToken);

        if (consent == null)
        {
            consent = new CustomerConsent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ConsentDate = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _dbContext.CustomerConsents.Add(consent);
        }

        consent.ConsentSource = source;
        consent.ConsentIpAddress = ipAddress;
        consent.ConsentUserAgent = userAgent;
        consent.UpdatedAt = DateTimeOffset.UtcNow;
        consent.UpdatedBy = changedByUserId;

        switch (type)
        {
            case ConsentType.Whatsapp: consent.AcceptsWhatsapp = accepted; break;
            case ConsentType.Email: consent.AcceptsEmail = accepted; break;
            case ConsentType.Sms: consent.AcceptsSms = accepted; break;
            case ConsentType.Marketing: consent.AcceptsMarketing = accepted; break;
            case ConsentType.Portal: consent.AcceptsPostSaleTransactional = accepted; break;
        }

        // If giving consent for a specific channel, un-set general opt-out if it was true.
        if (accepted && consent.OptOutGeneral)
        {
            consent.OptOutGeneral = false;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllAsync(
        Guid tenantId, 
        Guid customerId, 
        string source, 
        string? ipAddress = null, 
        string? userAgent = null, 
        string? changeReason = null, 
        Guid? changedByUserId = null,
        CancellationToken cancellationToken = default)
    {
        var consent = await _dbContext.CustomerConsents
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.CustomerId == customerId, cancellationToken);

        if (consent == null)
        {
            consent = new CustomerConsent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                ConsentDate = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _dbContext.CustomerConsents.Add(consent);
        }

        consent.AcceptsWhatsapp = false;
        consent.AcceptsEmail = false;
        consent.AcceptsSms = false;
        consent.AcceptsMarketing = false;
        consent.AcceptsPostSaleTransactional = false;
        consent.OptOutGeneral = true;

        consent.ConsentSource = source;
        consent.ConsentIpAddress = ipAddress;
        consent.ConsentUserAgent = userAgent;
        consent.UpdatedAt = DateTimeOffset.UtcNow;
        consent.UpdatedBy = changedByUserId;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
