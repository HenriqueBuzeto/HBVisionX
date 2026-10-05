using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.Commissions.Handlers;

public class ReverseCommissionCommandHandler : IRequestHandler<Commands.ReverseCommissionCommand, Unit>
{
    private readonly AppDbContext _context;

    public ReverseCommissionCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(Commands.ReverseCommissionCommand request, CancellationToken cancellationToken)
    {
        var existingAdjustment = await _context.CommissionAdjustments
            .FirstOrDefaultAsync(a => a.IdempotencyKey == request.IdempotencyKey, cancellationToken);
            
        if (existingAdjustment != null)
            return Unit.Value; // Idempotent success

        var query = _context.CommissionEntries.Where(c => c.TenantId == request.TenantId && c.SaleId == request.OriginalSaleId);
        
        if (request.SaleItemId.HasValue)
        {
            query = query.Where(c => c.SaleItemId == request.SaleItemId.Value);
        }
        
        var entries = await query.ToListAsync(cancellationToken);

        foreach (var entry in entries)
        {
            // Calculate max reversible (earned - already reversed)
            var maxReversible = entry.OriginalCommissionAmount - entry.AdjustedAmount;
            
            // Amount to apply for this entry
            var amountToReverse = request.SaleItemId.HasValue ? request.ReversalAmount : entry.NetCommissionAmount;
            
            if (amountToReverse > maxReversible)
                amountToReverse = maxReversible; // Over-reversal protection

            if (amountToReverse > 0)
            {
                var adj = new CommissionAdjustment
                {
                    Id = Guid.NewGuid(),
                    TenantId = request.TenantId,
                    BranchId = request.BranchId,
                    CommissionEntryId = entry.Id,
                    AdjustmentType = request.AdjustmentType,
                    Amount = amountToReverse,
                    SourceReturnId = request.SourceReturnId,
                    IdempotencyKey = request.IdempotencyKey,
                    Reason = $"Estorno automático. Origem: {request.AdjustmentType}"
                };

                _context.CommissionAdjustments.Add(adj);

                entry.AdjustedAmount += amountToReverse;
                entry.NetCommissionAmount = entry.OriginalCommissionAmount - entry.AdjustedAmount;
                entry.Version++;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
