using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class CrmSupervisorAgentService
{
    private readonly AppDbContext _dbContext;

    public CrmSupervisorAgentService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Determines if an automation should be handled by a human based on risk and value.
    /// </summary>
    public async Task<CrmSupervisorDecision> ShouldRequireHumanApprovalAsync(
        Guid tenantId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        // Get customer score
        var score = await _dbContext.CrmCustomerScores
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.CustomerId == customerId, cancellationToken);

        if (score is null)
        {
            // No score yet, allow automation for low-risk cases
            return new CrmSupervisorDecision
            {
                RequiresHumanApproval = false,
                Reason = "no_score",
                Confidence = 0.5m
            };
        }

        // Rule: High risk + High value = Human required
        if (score.RiskScore > 70 && score.LifetimeValue > 2000)
        {
            return new CrmSupervisorDecision
            {
                RequiresHumanApproval = true,
                Reason = "high_risk_high_value",
                Confidence = 0.9m,
                Recommendation = "Cliente de alto valor com alto risco de churn. Requer intervenção humana.",
                SuggestedAction = "ligar_agora"
            };
        }

        // Rule: Very high risk = Human required
        if (score.RiskScore > 85)
        {
            return new CrmSupervisorDecision
            {
                RequiresHumanApproval = true,
                Reason = "very_high_risk",
                Confidence = 0.85m,
                Recommendation = "Cliente em risco crítico. Requer intervenção humana.",
                SuggestedAction = "ligar_agora"
            };
        }

        // Rule: Very high value = Human required
        if (score.LifetimeValue > 5000)
        {
            return new CrmSupervisorDecision
            {
                RequiresHumanApproval = true,
                Reason = "very_high_value",
                Confidence = 0.8m,
                Recommendation = "Cliente de valor muito alto. Requer tratamento especial.",
                SuggestedAction = "tratamento_especial"
            };
        }

        // Rule: Low engagement + high value = Human required
        if (score.EngagementScore < 20 && score.LifetimeValue > 1500)
        {
            return new CrmSupervisorDecision
            {
                RequiresHumanApproval = true,
                Reason = "low_engagement_high_value",
                Confidence = 0.75m,
                Recommendation = "Cliente de alto valor com baixa engajamento. Tentar contato pessoal.",
                SuggestedAction = "contato_pessoal"
            };
        }

        // Default: Allow automation
        return new CrmSupervisorDecision
        {
            RequiresHumanApproval = false,
            Reason = "safe_to_automate",
            Confidence = 0.7m,
            Recommendation = "Cliente seguro para automação."
        };
    }

    /// <summary>
    /// Blocks an automation and creates a human task.
    /// </summary>
    public async Task<CrmAutomation> BlockForHumanApprovalAsync(
        Guid automationId,
        string reason,
        string recommendation,
        CancellationToken cancellationToken = default)
    {
        var automation = await _dbContext.CrmAutomations
            .FirstOrDefaultAsync(x => x.Id == automationId, cancellationToken);

        if (automation is null)
            throw new InvalidOperationException("Automation not found");

        automation.Status = "blocked";
        automation.FailureReason = $"Supervisor blocked: {reason}";
        automation.UpdatedAt = DateTimeOffset.UtcNow;

        // TODO: Create human task (could be implemented later)
        // For now, just log the block
        await _dbContext.SaveChangesAsync(cancellationToken);

        return automation;
    }
}

public sealed class CrmSupervisorDecision
{
    public bool RequiresHumanApproval { get; set; }
    public string Reason { get; set; } = string.Empty;
    public decimal Confidence { get; set; } // 0-1
    public string Recommendation { get; set; } = string.Empty;
    public string? SuggestedAction { get; set; }
}
