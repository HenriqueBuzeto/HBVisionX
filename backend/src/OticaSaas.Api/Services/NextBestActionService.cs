using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class NextBestActionService
{
    private readonly AppDbContext _dbContext;

    public NextBestActionService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Determines the next best action for a customer based on their history, scores, and optics-specific rules.
    /// </summary>
    public async Task<NextBestAction> GetNextBestActionAsync(
        Guid tenantId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        // Get customer
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == customerId, cancellationToken);

        if (customer is null)
            throw new InvalidOperationException("Customer not found");

        // Get customer score
        var score = await _dbContext.CrmCustomerScores
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.CustomerId == customerId, cancellationToken);

        // Get sales history
        var sales = await _dbContext.Sales
            .AsNoTracking()
            .Include(s => s.Items)
            .Where(x => x.CustomerId == customerId && x.TenantId == tenantId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;

        // Rule 1: 6+ months since last purchase → Glasses revision
        if (sales.Any())
        {
            var lastSale = sales.First();
            var monthsSinceLastPurchase = (now - lastSale.CreatedAt).TotalDays / 30;

            if (monthsSinceLastPurchase >= 6)
            {
                return new NextBestAction
                {
                    CustomerId = customerId,
                    Action = "send_whatsapp",
                    ActionType = "glasses_revision",
                    Reason = monthsSinceLastPurchase >= 12
                        ? $"Cliente sem compra há {monthsSinceLastPurchase:F0} meses - hora de revisar grau e lente"
                        : $"Cliente sem compra há {monthsSinceLastPurchase:F0} meses - hora de revisar grau",
                    Message = GenerateGlassesRevisionMessage(customer, monthsSinceLastPurchase),
                    ExpectedValue = score?.LifetimeValue * 0.2m ?? 300m,
                    Urgency = monthsSinceLastPurchase >= 12 ? "high" : "medium",
                    Confidence = 0.85m,
                    Channel = "whatsapp",
                    RequiresHuman = score?.LifetimeValue > 5000
                };
            }
        }

        // Rule 2: Bought frame → Suggest premium lens
        var lastFramePurchase = sales
            .SelectMany(s => s.Items)
            .Where(si => si.Description.ToLower().Contains("armação"))
            .OrderByDescending(si => si.CreatedAt)
            .FirstOrDefault();

        if (lastFramePurchase is not null)
        {
            var daysSinceFrame = (now - lastFramePurchase.CreatedAt).TotalDays;
            if (daysSinceFrame < 30) // Within 30 days of frame purchase
            {
                return new NextBestAction
                {
                    CustomerId = customerId,
                    Action = "send_whatsapp",
                    ActionType = "suggest_premium_lens",
                    Reason = "Cliente comprou armação recentemente - sugerir lente premium",
                    Message = $"Oi {customer.Name}, vi que você escolheu sua armação! 💎 Temos lentes premium que vão deixar sua visão incrível. Quer conhecer as opções?",
                    ExpectedValue = score?.LifetimeValue * 0.3m ?? 400m,
                    Urgency = "high",
                    Confidence = 0.9m,
                    Channel = "whatsapp",
                    RequiresHuman = false
                };
            }
        }

        // Rule 3: High risk + High value → Human approach
        if (score is not null && score.RiskScore > 70 && score.LifetimeValue > 2000)
        {
            return new NextBestAction
            {
                CustomerId = customerId,
                Action = "human_call",
                ActionType = "high_risk_high_value",
                Reason = $"Cliente de alto valor (R$ {score.LifetimeValue:F2}) com alto risco ({score.RiskScore:F0}%)",
                Message = "Cliente precisa de abordagem pessoal. Ligar para entender situação e oferecer solução.",
                ExpectedValue = score.LifetimeValue * 0.4m,
                Urgency = "high",
                Confidence = 0.95m,
                Channel = "phone",
                RequiresHuman = true
            };
        }

        // Rule 4: Very high value → Special treatment
        if (score is not null && score.LifetimeValue > 5000)
        {
            return new NextBestAction
            {
                CustomerId = customerId,
                Action = "human_call",
                ActionType = "vip_treatment",
                Reason = $"Cliente VIP (LTV: R$ {score.LifetimeValue:F2})",
                Message = "Cliente VIP requer tratamento especial. Contato pessoal preferencial.",
                ExpectedValue = score.LifetimeValue * 0.3m,
                Urgency = "medium",
                Confidence = 0.9m,
                Channel = "phone",
                RequiresHuman = true
            };
        }

        // Rule 5: Low engagement + High value → Personal contact
        if (score is not null && score.EngagementScore < 30 && score.LifetimeValue > 1500)
        {
            return new NextBestAction
            {
                CustomerId = customerId,
                Action = "send_whatsapp",
                ActionType = "re_engagement",
                Reason = $"Cliente de valor (R$ {score.LifetimeValue:F2}) com baixa engajamento ({score.EngagementScore:F0}%)",
                Message = $"Oi {customer.Name}, faz tempo que não falamos! Tudo bem? Temos novidades que podem te interessar 👓",
                ExpectedValue = score.LifetimeValue * 0.25m,
                Urgency = "medium",
                Confidence = 0.75m,
                Channel = "whatsapp",
                RequiresHuman = false
            };
        }

        // Rule 6: Inactive + Has insurance → Specific campaign
        if (score is not null && score.DaysSinceLastContact > 90)
        {
            // Check if customer has insurance (simplified - would need insurance data)
            // For now, assume based on high value
            if (score.LifetimeValue > 1000)
            {
                return new NextBestAction
                {
                    CustomerId = customerId,
                    Action = "send_whatsapp",
                    ActionType = "insurance_campaign",
                    Reason = $"Cliente inativo há {score.DaysSinceLastContact} dias - campanha convênio",
                    Message = $"Oi {customer.Name}, você sabia que pode usar seu convênio conosco? Temos condições especiais para você! 🎁",
                    ExpectedValue = score.LifetimeValue * 0.2m,
                    Urgency = "low",
                    Confidence = 0.7m,
                    Channel = "whatsapp",
                    RequiresHuman = false
                };
            }
        }

        // Rule 7: Ready to repurchase → Offer
        if (score is not null && score.RepurchaseScore > 80)
        {
            return new NextBestAction
            {
                CustomerId = customerId,
                Action = "send_whatsapp",
                ActionType = "repurchase_offer",
                Reason = $"Cliente com alta probabilidade de recompra ({score.RepurchaseScore:F0}%)",
                Message = $"Oi {customer.Name}, temos uma oferta especial para você! 🎉 Aproveite 15% de desconto em sua próxima compra.",
                ExpectedValue = score.LifetimeValue * 0.3m,
                Urgency = "high",
                Confidence = 0.8m,
                Channel = "whatsapp",
                RequiresHuman = false
            };
        }

        // Default: No specific action needed
        return new NextBestAction
        {
            CustomerId = customerId,
            Action = "no_action",
            ActionType = "no_action",
            Reason = "Cliente em situação estável - nenhuma ação imediata necessária",
            Message = string.Empty,
            ExpectedValue = 0,
            Urgency = "low",
            Confidence = 0.5m,
            Channel = null,
            RequiresHuman = false
        };
    }

    private string GenerateGlassesRevisionMessage(Customer customer, double monthsSinceLastPurchase)
    {
        if (monthsSinceLastPurchase >= 12)
        {
            return $"Oi {customer.Name}, já faz mais de 1 ano desde sua última visita! ⏰ Na ótica, é hora de revisar seu grau e lente para manter sua visão perfeita. Agende sua consulta!";
        }

        return $"Oi {customer.Name}, faz {monthsSinceLastPurchase:F0} meses desde sua última visita. Na ótica, recomendamos revisar seu grau a cada 6 meses. Quer agendar?";
    }

    /// <summary>
    /// Get next best actions for multiple customers (batch)
    /// </summary>
    public async Task<List<NextBestAction>> GetNextBestActionsBatchAsync(
        Guid tenantId,
        List<Guid> customerIds,
        CancellationToken cancellationToken = default)
    {
        var actions = new List<NextBestAction>();

        foreach (var customerId in customerIds)
        {
            try
            {
                var action = await GetNextBestActionAsync(tenantId, customerId, cancellationToken);
                actions.Add(action);
            }
            catch
            {
                // Skip failed customers
                continue;
            }
        }

        return actions;
    }
}

public sealed class NextBestAction
{
    public Guid CustomerId { get; set; }
    public string Action { get; set; } = string.Empty; // send_whatsapp, human_call, no_action
    public string ActionType { get; set; } = string.Empty; // glasses_revision, suggest_premium_lens, etc.
    public string Reason { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public decimal ExpectedValue { get; set; }
    public string Urgency { get; set; } = "low"; // low, medium, high
    public decimal Confidence { get; set; } // 0-1
    public string? Channel { get; set; } // whatsapp, phone, email
    public bool RequiresHuman { get; set; }
}
