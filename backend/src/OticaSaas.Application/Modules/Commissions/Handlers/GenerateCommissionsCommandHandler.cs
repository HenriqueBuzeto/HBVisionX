using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.Commissions.Handlers;

public class GenerateCommissionsCommandHandler : IRequestHandler<Commands.GenerateCommissionsCommand, Unit>
{
    private readonly AppDbContext _context;

    public GenerateCommissionsCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(Commands.GenerateCommissionsCommand request, CancellationToken cancellationToken)
    {
        // Must originate strictly from Sale completed
        var sale = await _context.Set<Sale>()
            .Include(s => s.Items)
            .FirstOrDefaultAsync(s => s.Id == request.SaleId && s.TenantId == request.TenantId, cancellationToken);

        if (sale == null)
            throw new NotFoundException(nameof(Sale), request.SaleId);

        if (sale.Status != "COMPLETED")
            throw new ValidationException("Comissões apenas podem ser geradas para Vendas concluídas.");

        // Fetch active rules for the branch, ordered by priority
        var activeRules = await _context.CommissionRules
            .Where(r => r.TenantId == request.TenantId 
                     && r.BranchId == sale.BranchId 
                     && r.IsActive 
                     && r.ValidFrom <= DateTimeOffset.UtcNow 
                     && (r.ValidUntil == null || r.ValidUntil > DateTimeOffset.UtcNow))
            .OrderByDescending(r => r.Priority)
            .ToListAsync(cancellationToken);

        var competency = DateTime.UtcNow.ToString("yyyy-MM");

        foreach (var item in sale.Items)
        {
            var idempotencyKey = $"COMM_GEN_{sale.Id}_{item.Id}";
            
            var existingEntry = await _context.CommissionEntries
                .FirstOrDefaultAsync(c => c.IdempotencyKey == idempotencyKey, cancellationToken);

            if (existingEntry != null)
                continue; // Skip duplicate

            // Rule engine: find first matching rule
            var matchedRule = activeRules.FirstOrDefault(r => 
                (r.SellerId == null || r.SellerId == sale.SellerId) &&
                (r.ProductId == null || r.ProductId == item.ProductId) &&
                (r.ProductCategoryId == null || r.ProductCategoryId == item.ProductCategoryId) &&
                (r.ProductBrandId == null || r.ProductBrandId == item.ProductBrandId));

            if (matchedRule != null)
            {
                // Eligible net value (snapshot unit price minus item discounts)
                var eligibleValue = (item.UnitPriceSnapshot * item.Quantity) - item.DiscountAmount;
                if (eligibleValue < 0) eligibleValue = 0;

                var commAmount = (eligibleValue * matchedRule.Percentage / 100m) + (matchedRule.FixedAmount ?? 0m);

                var entry = new CommissionEntry
                {
                    Id = Guid.NewGuid(),
                    TenantId = request.TenantId,
                    BranchId = sale.BranchId,
                    SellerId = sale.SellerId ?? Guid.Empty,
                    SaleId = sale.Id,
                    SaleItemId = item.Id,
                    AppliedRuleId = matchedRule.Id,
                    IdempotencyKey = idempotencyKey,
                    EligibleNetValue = eligibleValue,
                    AppliedPercentage = matchedRule.Percentage,
                    OriginalCommissionAmount = commAmount,
                    AdjustedAmount = 0,
                    NetCommissionAmount = commAmount,
                    PaidAmount = 0,
                    CompetencyPeriod = competency
                };

                _context.CommissionEntries.Add(entry);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
