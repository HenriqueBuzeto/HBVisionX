using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class CustomerConsentService
{
    private readonly AppDbContext _dbContext;

    public CustomerConsentService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CustomerConsent?> GetOrCreateAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
    {
        var consent = await _dbContext.CustomerConsents
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.CustomerId == customerId, cancellationToken);

        if (consent is null)
        {
            consent = new CustomerConsent
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CustomerId = customerId,
                AcceptsWhatsapp = false,
                AcceptsEmail = false,
                AcceptsSms = false,
                AcceptsMarketing = false,
                AcceptsPostSaleTransactional = false,
                OptOutGeneral = false,
                ConsentSource = "default",
                ConsentDate = DateTimeOffset.UtcNow,
                CreatedAt = DateTimeOffset.UtcNow
            };
            _dbContext.CustomerConsents.Add(consent);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return consent;
    }

    public async Task<bool> CanSendWhatsappAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
    {
        var consent = await GetOrCreateAsync(tenantId, customerId, cancellationToken);
        if (consent is null || consent.OptOutGeneral)
            return false;

        return consent.AcceptsWhatsapp;
    }

    public async Task<bool> CanSendEmailAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
    {
        var consent = await GetOrCreateAsync(tenantId, customerId, cancellationToken);
        if (consent is null || consent.OptOutGeneral)
            return false;

        return consent.AcceptsEmail;
    }

    public async Task<bool> CanSendSmsAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
    {
        var consent = await GetOrCreateAsync(tenantId, customerId, cancellationToken);
        if (consent is null || consent.OptOutGeneral)
            return false;

        return consent.AcceptsSms;
    }

    public async Task<bool> CanSendMarketingAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
    {
        var consent = await GetOrCreateAsync(tenantId, customerId, cancellationToken);
        if (consent is null || consent.OptOutGeneral)
            return false;

        return consent.AcceptsMarketing;
    }

    public async Task<bool> CanSendPostSaleTransactionalAsync(Guid tenantId, Guid customerId, CancellationToken cancellationToken = default)
    {
        var consent = await GetOrCreateAsync(tenantId, customerId, cancellationToken);
        if (consent is null || consent.OptOutGeneral)
            return false;

        return consent.AcceptsPostSaleTransactional;
    }

    public async Task UpdateConsentAsync(Guid tenantId, Guid customerId, string channel, bool accepted, string source, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default)
    {
        var consent = await GetOrCreateAsync(tenantId, customerId, cancellationToken);
        if (consent is null)
            throw new InvalidOperationException("Consent not found");

        switch (channel.ToLowerInvariant())
        {
            case "whatsapp":
                consent.AcceptsWhatsapp = accepted;
                break;
            case "email":
                consent.AcceptsEmail = accepted;
                break;
            case "sms":
                consent.AcceptsSms = accepted;
                break;
            case "marketing":
                consent.AcceptsMarketing = accepted;
                break;
            case "pos_venda":
            case "pos_venda_transactional":
                consent.AcceptsPostSaleTransactional = accepted;
                break;
            case "opt_out":
                consent.OptOutGeneral = accepted;
                break;
            default:
                throw new ArgumentException($"Unknown channel: {channel}");
        }

        consent.ConsentSource = source;
        consent.ConsentDate = DateTimeOffset.UtcNow;
        consent.ConsentIpAddress = ipAddress;
        consent.ConsentUserAgent = userAgent;
        consent.UpdatedAt = DateTimeOffset.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
