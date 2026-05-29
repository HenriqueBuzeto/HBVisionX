using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System.Text.Json;

namespace OticaSaas.Api.Services;

public sealed class CrmAiInsightsService
{
    private readonly AppDbContext _dbContext;

    public CrmAiInsightsService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Generate insights for a tenant based on customer scores, sales, and engagement data
    /// </summary>
    public async Task<List<CrmAiInsights>> GenerateInsightsAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var insights = new List<CrmAiInsights>();

        // Get customer scores
        var scores = await _dbContext.CrmCustomerScores
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .ToListAsync(cancellationToken);

        if (!scores.Any())
            return insights;

        // Insight 1: High risk customers
        var highRiskCustomers = scores.Where(x => x.RiskScore > 70).ToList();
        if (highRiskCustomers.Any())
        {
            insights.Add(new CrmAiInsights
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Category = "risk",
                Title = $"{highRiskCustomers.Count} clientes em alto risco de churn",
                Description = "Clientes com alto risco de abandonar a loja. Ação imediata recomendada.",
                Recommendation = "Contatar clientes de alto valor via telefone ou WhatsApp urgente.",
                Data = JsonSerializer.Serialize(new { count = highRiskCustomers.Count, avgRiskScore = highRiskCustomers.Average(x => x.RiskScore) }),
                ImpactScore = highRiskCustomers.Average(x => x.RiskScore),
                AffectedCustomers = highRiskCustomers.Count,
                PotentialRevenue = highRiskCustomers.Sum(x => x.LifetimeValue),
                Status = "pending",
                IsActionable = true,
                Priority = 90,
                GeneratedBy = "system",
                GeneratedAt = DateTimeOffset.UtcNow
            });
        }

        // Insight 2: High repurchase probability
        var readyToRepurchase = scores.Where(x => x.RepurchaseScore > 80).ToList();
        if (readyToRepurchase.Any())
        {
            insights.Add(new CrmAiInsights
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Category = "opportunity",
                Title = $"{readyToRepurchase.Count} clientes prontos para recompra",
                Description = "Clientes com alta probabilidade de realizar nova compra.",
                Recommendation = "Enviar oferta personalizada ou desconto exclusivo para estes clientes.",
                Data = JsonSerializer.Serialize(new { count = readyToRepurchase.Count, avgRepurchaseScore = readyToRepurchase.Average(x => x.RepurchaseScore) }),
                ImpactScore = readyToRepurchase.Average(x => x.RepurchaseScore),
                AffectedCustomers = readyToRepurchase.Count,
                PotentialRevenue = readyToRepurchase.Sum(x => x.LifetimeValue * 0.3m), // Assume 30% will buy
                Status = "pending",
                IsActionable = true,
                Priority = 70,
                GeneratedBy = "system",
                GeneratedAt = DateTimeOffset.UtcNow
            });
        }

        // Insight 3: Low engagement
        var lowEngagement = scores.Where(x => x.EngagementScore < 30).ToList();
        if (lowEngagement.Any())
        {
            insights.Add(new CrmAiInsights
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Category = "behavior",
                Title = $"{lowEngagement.Count} clientes com baixa engajamento",
                Description = "Clientes que não respondem às mensagens CRM.",
                Recommendation = "Testar diferentes canais de comunicação (telefone, email) ou revisar conteúdo das mensagens.",
                Data = JsonSerializer.Serialize(new { count = lowEngagement.Count, avgEngagementScore = lowEngagement.Average(x => x.EngagementScore) }),
                ImpactScore = 100 - lowEngagement.Average(x => x.EngagementScore),
                AffectedCustomers = lowEngagement.Count,
                PotentialRevenue = null,
                Status = "pending",
                IsActionable = true,
                Priority = 60,
                GeneratedBy = "system",
                GeneratedAt = DateTimeOffset.UtcNow
            });
        }

        // Insight 4: High value inactive
        var highValueInactive = scores.Where(x => x.LifetimeValue > 2000 && x.DaysSinceLastContact > 60).ToList();
        if (highValueInactive.Any())
        {
            insights.Add(new CrmAiInsights
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Category = "opportunity",
                Title = $"{highValueInactive.Count} clientes de alto valor inativos",
                Description = "Clientes com alto valor que não são contatados há mais de 60 dias.",
                Recommendation = "Priorizar reativação destes clientes com abordagem personalizada.",
                Data = JsonSerializer.Serialize(new { count = highValueInactive.Count, avgLifetimeValue = highValueInactive.Average(x => x.LifetimeValue) }),
                ImpactScore = highValueInactive.Average(x => x.LifetimeValue) / 100m,
                AffectedCustomers = highValueInactive.Count,
                PotentialRevenue = highValueInactive.Sum(x => x.LifetimeValue * 0.2m),
                Status = "pending",
                IsActionable = true,
                Priority = 85,
                GeneratedBy = "system",
                GeneratedAt = DateTimeOffset.UtcNow
            });
        }

        // Insight 5: Average ticket analysis
        var avgTicket = scores.Average(x => x.AverageTicket);
        if (avgTicket > 0)
        {
            insights.Add(new CrmAiInsights
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Category = "sales",
                Title = $"Ticket médio: R$ {avgTicket:F2}",
                Description = "Análise do ticket médio dos clientes.",
                Recommendation = avgTicket < 200 ? "Considerar estratégias de upsell para aumentar ticket médio." : "Ticket médio saudável. Focar em retenção.",
                Data = JsonSerializer.Serialize(new { avgTicket }),
                ImpactScore = 50,
                AffectedCustomers = null,
                PotentialRevenue = null,
                Status = "pending",
                IsActionable = true,
                Priority = 40,
                GeneratedBy = "system",
                GeneratedAt = DateTimeOffset.UtcNow
            });
        }

        // Save insights to database
        foreach (var insight in insights)
        {
            // Check if similar insight already exists (by title and category)
            var existing = await _dbContext.CrmAiInsights
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Category == insight.Category && x.Title == insight.Title, cancellationToken);

            if (existing is null)
            {
                _dbContext.CrmAiInsights.Add(insight);
            }
            else
            {
                // Update existing insight with fresh data
                existing.Description = insight.Description;
                existing.Recommendation = insight.Recommendation;
                existing.Data = insight.Data;
                existing.ImpactScore = insight.ImpactScore;
                existing.AffectedCustomers = insight.AffectedCustomers;
                existing.PotentialRevenue = insight.PotentialRevenue;
                existing.GeneratedAt = insight.GeneratedAt;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return insights;
    }

    /// <summary>
    /// Get insights for a tenant
    /// </summary>
    public async Task<List<CrmAiInsights>> GetInsightsAsync(
        Guid tenantId,
        string? category = null,
        string? status = null,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CrmAiInsights
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId);

        if (!string.IsNullOrEmpty(category))
            query = query.Where(x => x.Category == category);

        if (!string.IsNullOrEmpty(status))
            query = query.Where(x => x.Status == status);

        return await query
            .OrderByDescending(x => x.Priority)
            .ThenByDescending(x => x.GeneratedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Dismiss an insight
    /// </summary>
    public async Task DismissInsightAsync(
        Guid tenantId,
        Guid insightId,
        Guid dismissedBy,
        CancellationToken cancellationToken = default)
    {
        var insight = await _dbContext.CrmAiInsights
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == insightId, cancellationToken);

        if (insight is null)
            throw new InvalidOperationException("Insight not found");

        insight.Status = "dismissed";
        insight.DismissedAt = DateTimeOffset.UtcNow;
        insight.DismissedBy = dismissedBy;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Mark insight as actioned
    /// </summary>
    public async Task ActionInsightAsync(
        Guid tenantId,
        Guid insightId,
        Guid reviewedBy,
        CancellationToken cancellationToken = default)
    {
        var insight = await _dbContext.CrmAiInsights
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == insightId, cancellationToken);

        if (insight is null)
            throw new InvalidOperationException("Insight not found");

        insight.Status = "actioned";
        insight.ReviewedAt = DateTimeOffset.UtcNow;
        insight.ReviewedBy = reviewedBy;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
