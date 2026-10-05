using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Billing;

public sealed class BillingService
{
    private readonly AppDbContext _dbContext;

    public BillingService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // ==========================================
    // 1. PRORATION & PLAN CONSTRAINTS
    // ==========================================

    public async Task<decimal> CalculateProratedAmountAsync(
        TenantSubscription subscription,
        SubscriptionPlan newPlan,
        DateTimeOffset currentDate,
        CancellationToken cancellationToken)
    {
        var currentPlan = await _dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Id == subscription.SubscriptionPlanId, cancellationToken);

        if (currentPlan == null) return newPlan.MonthlyPrice;

        var totalDays = (subscription.PeriodEnd - subscription.PeriodStart).TotalDays;
        if (totalDays <= 0) totalDays = 30.0;

        var remainingDays = (subscription.PeriodEnd - currentDate).TotalDays;
        if (remainingDays < 0) remainingDays = 0;

        double fraction = remainingDays / totalDays;

        decimal currentPlanValue = currentPlan.MonthlyPrice * (decimal)fraction;
        decimal newPlanValue = newPlan.MonthlyPrice * (decimal)fraction;

        decimal difference = newPlanValue - currentPlanValue;
        return difference > 0 ? difference : 0; // If negative, we credit the tenant (refund value)
    }

    public async Task ApplyUpgradeAsync(
        Guid tenantId,
        Guid newPlanId,
        DateTimeOffset currentDate,
        CancellationToken cancellationToken)
    {
        var subscription = await _dbContext.TenantSubscriptions
            .FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);

        if (subscription == null)
        {
            throw new InvalidOperationException("Assinatura não encontrada.");
        }

        var newPlan = await _dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Id == newPlanId, cancellationToken);

        if (newPlan == null)
        {
            throw new InvalidOperationException("Plano não encontrado.");
        }

        var proratedAmount = await CalculateProratedAmountAsync(subscription, newPlan, currentDate, cancellationToken);

        // Generate invoice for proration difference
        if (proratedAmount > 0)
        {
            var invoice = new SubscriptionInvoice
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Amount = proratedAmount,
                Status = "open",
                DueDate = DateOnly.FromDateTime(currentDate.DateTime).AddDays(3),
                IssueDate = DateOnly.FromDateTime(currentDate.DateTime),
                InvoiceNumber = $"INV-{DateTime.UtcNow.Ticks}",
                BillingCycle = "monthly",
                Currency = "BRL"
            };
            _dbContext.SubscriptionInvoices.Add(invoice);
        }

        subscription.SubscriptionPlanId = newPlanId;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    // ==========================================
    // 2. DELINQUENCY RULES & SUSPENSION
    // ==========================================

    public async Task ProcessDelinquencyCheckAsync(DateTimeOffset currentDate, CancellationToken cancellationToken)
    {
        var limitDate = DateOnly.FromDateTime(currentDate.DateTime);
        var unpaidInvoices = await _dbContext.SubscriptionInvoices
            .Where(i => i.Status == "open" && i.DueDate < limitDate)
            .ToListAsync(cancellationToken);

        foreach (var invoice in unpaidInvoices)
        {
            var delayDays = DateOnly.FromDateTime(currentDate.DateTime).DayNumber - invoice.DueDate.DayNumber;
            var subscription = await _dbContext.TenantSubscriptions
                .FirstOrDefaultAsync(s => s.TenantId == invoice.TenantId, cancellationToken);

            if (subscription == null) continue;

            if (delayDays >= 30)
            {
                subscription.Status = "canceled";
                invoice.Status = "voided";
                invoice.CancelledAt = currentDate;
            }
            else if (delayDays >= 10)
            {
                subscription.Status = "suspended";
            }
            else if (delayDays >= 7)
            {
                subscription.Status = "blocked";
            }
            
            // Log collection events or notifications triggers
            invoice.LastNotificationSentAt = currentDate;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    // ==========================================
    // 3. REPRESENTATIVES & COMMISSIONS
    // ==========================================

    public async Task PayInvoiceAsync(Guid invoiceId, Guid representativeId, CancellationToken cancellationToken)
    {
        var invoice = await _dbContext.SubscriptionInvoices
            .FirstOrDefaultAsync(i => i.Id == invoiceId && i.Status == "open", cancellationToken);

        if (invoice == null)
        {
            throw new InvalidOperationException("Fatura não encontrada ou já quitada.");
        }

        var rep = await _dbContext.PartnerRepresentatives
            .FirstOrDefaultAsync(r => r.Id == representativeId, cancellationToken);

        if (rep == null)
        {
            throw new InvalidOperationException("Representante comercial não encontrado.");
        }

        invoice.Status = "paid";
        invoice.PaidAt = DateTimeOffset.UtcNow;

        // Calculate commission
        var commissionAmount = invoice.Amount * (decimal)(rep.CommissionRate / 100.0);

        var commissionLog = new RepresentativeCommissionLog
        {
            Id = Guid.NewGuid(),
            PartnerRepresentativeId = representativeId,
            SubscriptionInvoiceId = invoiceId,
            CommissionAmount = commissionAmount,
            CreatedAt = DateTimeOffset.UtcNow,
            PaidAt = DateTimeOffset.UtcNow
        };

        _dbContext.RepresentativeCommissionLogs.Add(commissionLog);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
