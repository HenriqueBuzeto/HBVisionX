using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class CustomerScoringService
{
    private readonly AppDbContext _dbContext;

    public CustomerScoringService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Calculate scores for a single customer
    /// </summary>
    public async Task<CrmCustomerScores> CalculateScoresAsync(
        Guid tenantId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == customerId, cancellationToken);

        if (customer is null)
            throw new InvalidOperationException("Customer not found");

        // Get sales data
        var sales = await _dbContext.Sales
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CustomerId == customerId && x.DeletedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        // Get CRM engagement data
        var auditLogs = await _dbContext.CrmAuditLogs
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.CustomerId == customerId)
            .ToListAsync(cancellationToken);

        // Calculate RFM
        var (recencyScore, frequencyScore, monetaryScore, lastPurchaseAt) = CalculateRfm(sales);

        // Calculate Engagement
        var (engagementScore, messagesSent, messagesResponded) = CalculateEngagement(auditLogs);

        // Calculate Risk
        var (riskScore, riskReason, daysSinceLastContact) = CalculateRisk(sales, auditLogs, lastPurchaseAt);

        // Calculate Repurchase & LTV
        var (repurchaseScore, lifetimeValue, averageTicket, purchaseCount, totalSpent) = CalculateRepurchase(sales);

        var score = new CrmCustomerScores
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CustomerId = customerId,

            // RFM
            RecencyScore = recencyScore,
            FrequencyScore = frequencyScore,
            MonetaryScore = monetaryScore,

            // Engagement
            EngagementScore = engagementScore,
            MessagesSent = messagesSent,
            MessagesResponded = messagesResponded,

            // Risk
            RiskScore = riskScore,
            RiskReason = riskReason,
            DaysSinceLastContact = daysSinceLastContact,

            // Repurchase
            RepurchaseScore = repurchaseScore,
            LifetimeValue = lifetimeValue,
            AverageTicket = averageTicket,
            PurchaseCount = purchaseCount,
            TotalSpent = totalSpent,

            // Metadata
            LastCalculatedAt = DateTimeOffset.UtcNow,
            LastPurchaseAt = lastPurchaseAt,
            LastContactAt = auditLogs.Any() ? auditLogs.Max(x => x.CreatedAt) : null
        };

        // Upsert score
        var existing = await _dbContext.CrmCustomerScores
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.CustomerId == customerId, cancellationToken);

        if (existing is not null)
        {
            existing.RecencyScore = score.RecencyScore;
            existing.FrequencyScore = score.FrequencyScore;
            existing.MonetaryScore = score.MonetaryScore;
            existing.EngagementScore = score.EngagementScore;
            existing.MessagesSent = score.MessagesSent;
            existing.MessagesResponded = score.MessagesResponded;
            existing.RiskScore = score.RiskScore;
            existing.RiskReason = score.RiskReason;
            existing.DaysSinceLastContact = score.DaysSinceLastContact;
            existing.RepurchaseScore = score.RepurchaseScore;
            existing.LifetimeValue = score.LifetimeValue;
            existing.AverageTicket = score.AverageTicket;
            existing.PurchaseCount = score.PurchaseCount;
            existing.TotalSpent = score.TotalSpent;
            existing.LastCalculatedAt = score.LastCalculatedAt;
            existing.LastPurchaseAt = score.LastPurchaseAt;
            existing.LastContactAt = score.LastContactAt;
        }
        else
        {
            _dbContext.CrmCustomerScores.Add(score);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return existing ?? score;
    }

    /// <summary>
    /// Calculate scores for all customers in a tenant
    /// </summary>
    public async Task<int> CalculateAllScoresAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var customerIds = await _dbContext.Customers
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.DeletedAt == null)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        foreach (var customerId in customerIds)
        {
            await CalculateScoresAsync(tenantId, customerId, cancellationToken);
        }

        return customerIds.Count;
    }

    private (decimal RecencyScore, decimal FrequencyScore, decimal MonetaryScore, DateTimeOffset? LastPurchaseAt) CalculateRfm(List<Domain.Entities.Sale> sales)
    {
        if (!sales.Any())
            return (0, 0, 0, null);

        var lastPurchase = sales.First();
        var lastPurchaseAt = lastPurchase.CreatedAt;
        var daysSincePurchase = (DateTimeOffset.UtcNow - lastPurchaseAt).TotalDays;

        // Recency: more recent = higher score (0-100)
        // 0 days = 100, 365 days = 0
        var recencyScore = Math.Max(0, 100 - (decimal)(daysSincePurchase / 365 * 100));

        // Frequency: more purchases = higher score (0-100)
        // 1 purchase = 20, 10+ purchases = 100
        var frequencyScore = Math.Min(100, sales.Count * 10m);

        // Monetary: higher spend = higher score (0-100)
        // Based on total spend normalized against average (simplified)
        var totalSpent = sales.Sum(x => x.TotalAmount);
        var monetaryScore = Math.Min(100, totalSpent / 100m); // R$100 = 1 point, max 100

        return (recencyScore, frequencyScore, monetaryScore, lastPurchaseAt);
    }

    private (decimal EngagementScore, int MessagesSent, int MessagesResponded) CalculateEngagement(List<CrmAuditLog> logs)
    {
        var messagesSent = logs.Count(x => x.Action == "message_sent" || x.Action == "message_rendered");
        var messagesResponded = logs.Count(x => x.Action == "message_responded");

        // Engagement: response rate (0-100)
        var engagementScore = messagesSent > 0
            ? (decimal)messagesResponded / messagesSent * 100
            : 0;

        return (engagementScore, messagesSent, messagesResponded);
    }

    private (decimal RiskScore, string? RiskReason, int DaysSinceLastContact) CalculateRisk(
        List<Domain.Entities.Sale> sales,
        List<CrmAuditLog> logs,
        DateTimeOffset? lastPurchaseAt)
    {
        var daysSinceLastContact = 0;
        string? riskReason = null;
        decimal riskScore = 0;

        if (lastPurchaseAt.HasValue)
        {
            daysSinceLastContact = (int)(DateTimeOffset.UtcNow - lastPurchaseAt.Value).TotalDays;
        }

        // Risk factors
        if (daysSinceLastContact > 180)
        {
            riskScore += 50;
            riskReason = "long_inactive";
        }
        else if (daysSinceLastContact > 90)
        {
            riskScore += 30;
            riskReason = "moderate_inactive";
        }

        // Low engagement increases risk
        var engagementScore = logs.Any() ? (decimal)logs.Count(x => x.Action == "message_responded") / logs.Count * 100 : 0;
        if (engagementScore < 20)
        {
            riskScore += 30;
            riskReason = riskReason ?? "low_engagement";
        }

        // Low spend increases risk
        if (sales.Any())
        {
            var avgTicket = sales.Average(x => x.TotalAmount);
            if (avgTicket < 100)
            {
                riskScore += 20;
                riskReason = riskReason ?? "low_spend";
            }
        }

        // Cap at 100
        riskScore = Math.Min(100, riskScore);

        return (riskScore, riskReason, daysSinceLastContact);
    }

    private (decimal RepurchaseScore, decimal LifetimeValue, decimal AverageTicket, int PurchaseCount, decimal TotalSpent) CalculateRepurchase(List<Domain.Entities.Sale> sales)
    {
        if (!sales.Any())
            return (0, 0, 0, 0, 0);

        var purchaseCount = sales.Count;
        var totalSpent = sales.Sum(x => x.TotalAmount);
        var averageTicket = totalSpent / purchaseCount;

        // Lifetime value: simplified (total spent * expected future purchases)
        var lifetimeValue = totalSpent * 1.5m; // Assume 1.5x current value

        // Repurchase score: based on recency and frequency
        var daysSincePurchase = (DateTimeOffset.UtcNow - sales.First().CreatedAt).TotalDays;
        var repurchaseScore = 0m;

        if (daysSincePurchase < 30)
            repurchaseScore = 80;
        else if (daysSincePurchase < 90)
            repurchaseScore = 60;
        else if (daysSincePurchase < 180)
            repurchaseScore = 40;
        else
            repurchaseScore = 20;

        // Adjust by frequency
        if (purchaseCount > 5)
            repurchaseScore += 20;
        else if (purchaseCount > 2)
            repurchaseScore += 10;

        repurchaseScore = Math.Min(100, repurchaseScore);

        return (repurchaseScore, lifetimeValue, averageTicket, purchaseCount, totalSpent);
    }
}
