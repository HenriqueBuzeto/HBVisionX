using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.SalesGoals.Handlers;

public class UpdateSalesGoalProgressCommandHandler : IRequestHandler<Commands.UpdateSalesGoalProgressCommand, Unit>
{
    private readonly AppDbContext _context;

    public UpdateSalesGoalProgressCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(Commands.UpdateSalesGoalProgressCommand request, CancellationToken cancellationToken)
    {
        // Check idempotency (prevent duplicate goal adjustments for the same event)
        var hasLogged = await _context.SalesGoalEventLogs.AnyAsync(l => 
            l.Reason != null && l.Reason.Contains(request.IdempotencyKey), cancellationToken);
            
        if (hasLogged)
            return Unit.Value;

        // Fetch applicable goals (Seller specific, Branch specific, and Tenant wide)
        var goalsToUpdate = await _context.SalesGoals
            .Where(g => g.TenantId == request.TenantId && g.CompetencyPeriod == request.CompetencyPeriod && g.Status == "ACTIVE")
            .Where(g => 
                (g.SellerId == request.SellerId && g.BranchId == request.BranchId) || // Seller Goal
                (g.SellerId == null && g.BranchId == request.BranchId) || // Branch Goal
                (g.SellerId == null && g.BranchId == null) // Tenant Global Goal
            )
            .ToListAsync(cancellationToken);

        foreach (var goal in goalsToUpdate)
        {
            var previous = goal.RealizedAmount;
            goal.RealizedAmount += request.DeltaAmount;
            
            // Prevent negative realized amount just in case, though logically it shouldn't happen
            if (goal.RealizedAmount < 0) goal.RealizedAmount = 0;
            
            goal.Version++;

            var log = new SalesGoalEventLog
            {
                Id = Guid.NewGuid(),
                SalesGoalId = goal.Id,
                TenantId = goal.TenantId,
                EventType = request.DeltaAmount > 0 ? "REALIZED_INCREASED" : "REALIZED_DECREASED",
                PreviousRealized = previous,
                NewRealized = goal.RealizedAmount,
                SourceSaleId = request.SourceSaleId,
                SourceReturnId = request.SourceReturnId,
                Reason = $"{request.Reason} [IDEM:{request.IdempotencyKey}]"
            };
            
            _context.SalesGoalEventLogs.Add(log);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
