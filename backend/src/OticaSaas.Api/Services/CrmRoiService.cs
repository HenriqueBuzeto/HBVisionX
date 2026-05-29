using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class CrmRoiService
{
    private readonly AppDbContext _dbContext;

    public CrmRoiService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Gets ROI metrics for a tenant within a date range.
    /// </summary>
    public async Task<CrmRoiResponse> GetRoiMetricsAsync(
        Guid tenantId,
        DateTimeOffset? startDate = null,
        DateTimeOffset? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var start = startDate ?? DateTimeOffset.UtcNow.AddDays(-30);
        var end = endDate ?? DateTimeOffset.UtcNow;

        // Revenue from campaigns
        var campaignRevenue = await _dbContext.CrmCampaignTargets
            .AsNoTracking()
            .Where(x =>
                x.TenantId == tenantId &&
                x.ConvertedAt.HasValue &&
                x.ConvertedAt >= start &&
                x.ConvertedAt <= end &&
                x.ConversionSource == "campaign" &&
                x.ActualRevenue.HasValue)
            .SumAsync(x => x.ActualRevenue!.Value, cancellationToken);

        // Revenue from automations (simplified - using CrmCampaignTarget with automation source)
        var automationRevenue = await _dbContext.CrmCampaignTargets
            .AsNoTracking()
            .Where(x =>
                x.TenantId == tenantId &&
                x.ConvertedAt.HasValue &&
                x.ConvertedAt >= start &&
                x.ConvertedAt <= end &&
                x.ConversionSource == "automation" &&
                x.ActualRevenue.HasValue)
            .SumAsync(x => x.ActualRevenue!.Value, cancellationToken);

        // Revenue from manual/inbox (conversations that led to sales)
        var manualRevenue = await _dbContext.CrmCampaignTargets
            .AsNoTracking()
            .Where(x =>
                x.TenantId == tenantId &&
                x.ConvertedAt.HasValue &&
                x.ConvertedAt >= start &&
                x.ConvertedAt <= end &&
                x.ConversionSource == "manual" &&
                x.ActualRevenue.HasValue)
            .SumAsync(x => x.ActualRevenue!.Value, cancellationToken);

        var totalRevenue = campaignRevenue + automationRevenue + manualRevenue;

        // Conversion metrics
        var totalCampaignTargets = await _dbContext.CrmCampaignTargets
            .AsNoTracking()
            .Where(x =>
                x.TenantId == tenantId &&
                x.CreatedAt >= start &&
                x.CreatedAt <= end)
            .CountAsync(cancellationToken);

        var convertedCampaignTargets = await _dbContext.CrmCampaignTargets
            .AsNoTracking()
            .Where(x =>
                x.TenantId == tenantId &&
                x.ConvertedAt.HasValue &&
                x.ConvertedAt >= start &&
                x.ConvertedAt <= end)
            .CountAsync(cancellationToken);

        var conversionRate = totalCampaignTargets > 0
            ? (decimal)convertedCampaignTargets / totalCampaignTargets * 100
            : 0;

        // Recovered customers (customers who made a sale after CRM contact)
        var recoveredCustomerIds = await _dbContext.CrmCampaignTargets
            .AsNoTracking()
            .Where(x =>
                x.TenantId == tenantId &&
                x.ConvertedAt.HasValue &&
                x.ConvertedAt >= start &&
                x.ConvertedAt <= end)
            .Select(x => x.CustomerId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var recoveredCustomersCount = recoveredCustomerIds.Count;

        // Average ticket for recovered customers
        decimal averageRecoveredTicket = 0;
        if (recoveredCustomersCount > 0)
        {
            var recoveredRevenue = await _dbContext.CrmCampaignTargets
                .AsNoTracking()
                .Where(x =>
                    x.TenantId == tenantId &&
                    x.ConvertedAt.HasValue &&
                    x.ConvertedAt >= start &&
                    x.ConvertedAt <= end &&
                    x.ActualRevenue.HasValue)
                .SumAsync(x => x.ActualRevenue!.Value, cancellationToken);

            averageRecoveredTicket = recoveredRevenue / recoveredCustomersCount;
        }

        return new CrmRoiResponse
        {
            StartDate = start,
            EndDate = end,
            TotalRevenue = totalRevenue,
            CampaignRevenue = campaignRevenue,
            AutomationRevenue = automationRevenue,
            ManualRevenue = manualRevenue,
            ConversionRate = conversionRate,
            RecoveredCustomers = recoveredCustomersCount,
            AverageRecoveredTicket = averageRecoveredTicket
        };
    }

    /// <summary>
    /// Attributes revenue from a sale to the last CRM contact within the attribution window.
    /// </summary>
    public async Task AttributeRevenueAsync(
        Guid tenantId,
        Guid customerId,
        Guid saleId,
        decimal saleAmount,
        int attributionWindowDays = 7,
        CancellationToken cancellationToken = default)
    {
        var windowStart = DateTimeOffset.UtcNow.AddDays(-attributionWindowDays);

        // Check for campaign targets
        var lastCampaignTarget = await _dbContext.CrmCampaignTargets
            .Where(x =>
                x.TenantId == tenantId &&
                x.CustomerId == customerId &&
                x.SentAt.HasValue &&
                x.SentAt >= windowStart &&
                !x.ConvertedAt.HasValue)
            .OrderByDescending(x => x.SentAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastCampaignTarget != null)
        {
            lastCampaignTarget.ConvertedAt = DateTimeOffset.UtcNow;
            lastCampaignTarget.ConversionSaleId = saleId;
            lastCampaignTarget.ActualRevenue = saleAmount;
            lastCampaignTarget.ConversionSource = "campaign";
            lastCampaignTarget.UpdatedAt = DateTimeOffset.UtcNow;

            // Update campaign execution metrics
            await UpdateCampaignExecutionMetricsAsync(
                tenantId,
                lastCampaignTarget.CampaignId,
                cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        // Check for automations
        var lastAutomationExecution = await _dbContext.CrmAutomationExecutions
            .Where(x =>
                x.TenantId == tenantId &&
                x.Automation.CustomerId == customerId &&
                x.CompletedAt.HasValue &&
                x.CompletedAt >= windowStart)
            .OrderByDescending(x => x.CompletedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastAutomationExecution != null)
        {
            // Create a campaign target entry for automation attribution
            var automationTarget = new Domain.Entities.CrmCampaignTarget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CampaignId = Guid.Empty, // No campaign
                CustomerId = customerId,
                Status = "sent",
                PhoneNumber = string.Empty,
                Message = string.Empty,
                SentAt = lastAutomationExecution.CompletedAt,
                ConvertedAt = DateTimeOffset.UtcNow,
                ConversionSaleId = saleId,
                ActualRevenue = saleAmount,
                ConversionSource = "automation",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.CrmCampaignTargets.Add(automationTarget);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        // Check for inbox/conversations
        var lastConversation = await _dbContext.CrmConversations
            .Where(x =>
                x.TenantId == tenantId &&
                x.CustomerId == customerId &&
                x.LastActivityAt >= windowStart &&
                x.Status != "closed")
            .OrderByDescending(x => x.LastActivityAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastConversation != null)
        {
            // Create a campaign target entry for manual attribution
            var manualTarget = new Domain.Entities.CrmCampaignTarget
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CampaignId = Guid.Empty, // No campaign
                CustomerId = customerId,
                Status = "sent",
                PhoneNumber = lastConversation.PhoneNumber,
                Message = string.Empty,
                SentAt = lastConversation.LastActivityAt,
                ConvertedAt = DateTimeOffset.UtcNow,
                ConversionSaleId = saleId,
                ActualRevenue = saleAmount,
                ConversionSource = "manual",
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };

            _dbContext.CrmCampaignTargets.Add(manualTarget);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        // No CRM contact found within attribution window
    }

    private async Task UpdateCampaignExecutionMetricsAsync(
        Guid tenantId,
        Guid campaignId,
        CancellationToken cancellationToken)
    {
        var execution = await _dbContext.CrmCampaignExecutions
            .Where(x =>
                x.TenantId == tenantId &&
                x.CampaignId == campaignId &&
                x.Status == "running")
            .OrderByDescending(x => x.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (execution == null)
            return;

        // Recalculate metrics
        var totalRevenue = await _dbContext.CrmCampaignTargets
            .Where(x =>
                x.TenantId == tenantId &&
                x.CampaignId == campaignId &&
                x.ActualRevenue.HasValue)
            .SumAsync(x => x.ActualRevenue!.Value, cancellationToken);

        var convertedCount = await _dbContext.CrmCampaignTargets
            .Where(x =>
                x.TenantId == tenantId &&
                x.CampaignId == campaignId &&
                x.ConvertedAt.HasValue)
            .CountAsync(cancellationToken);

        var conversionRate = execution.TotalTargets > 0
            ? (decimal)convertedCount / execution.TotalTargets * 100
            : 0;

        execution.TotalRevenueGenerated = totalRevenue;
        execution.ConvertedCount = convertedCount;
        execution.ConversionRate = conversionRate;
    }
}

public sealed class CrmRoiResponse
{
    public DateTimeOffset StartDate { get; set; }
    public DateTimeOffset EndDate { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal CampaignRevenue { get; set; }
    public decimal AutomationRevenue { get; set; }
    public decimal ManualRevenue { get; set; }
    public decimal ConversionRate { get; set; }
    public int RecoveredCustomers { get; set; }
    public decimal AverageRecoveredTicket { get; set; }
}
