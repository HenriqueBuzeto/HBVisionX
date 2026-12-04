using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Modules.Commissions.Commands;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.Commissions.Handlers;

public class CommissionBatchActionHandlers :
    IRequestHandler<ApproveCommissionsCommand, int>,
    IRequestHandler<SettleCommissionBatchCommand, Guid>
{
    private readonly AppDbContext _context;

    public CommissionBatchActionHandlers(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> Handle(ApproveCommissionsCommand request, CancellationToken cancellationToken)
    {
        var query = _context.CommissionEntries
            .Where(c => c.TenantId == request.TenantId && c.CompetencyPeriod == request.CompetencyPeriod && c.Status == "PENDING");

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            query = query.Where(c => c.BranchId == request.BranchId.Value);
        }

        if (request.SellerId.HasValue && request.SellerId.Value != Guid.Empty)
        {
            query = query.Where(c => c.SellerId == request.SellerId.Value);
        }

        var entries = await query.ToListAsync(cancellationToken);

        foreach (var entry in entries)
        {
            entry.Status = "APPROVED";
            entry.Version++;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return entries.Count;
    }

    public async Task<Guid> Handle(SettleCommissionBatchCommand request, CancellationToken cancellationToken)
    {
        // Check idempotency
        var existingSettlement = await _context.CommissionSettlements
            .FirstOrDefaultAsync(s => s.TenantId == request.TenantId &&
                                      s.BranchId == request.BranchId &&
                                      s.SellerId == request.SellerId &&
                                      s.CompetencyPeriod == request.CompetencyPeriod &&
                                      s.Status == "PAID",
                                 cancellationToken);

        if (existingSettlement != null)
        {
            return existingSettlement.Id;
        }

        var entries = await _context.CommissionEntries
            .Where(c => c.TenantId == request.TenantId &&
                        c.BranchId == request.BranchId &&
                        c.SellerId == request.SellerId &&
                        c.CompetencyPeriod == request.CompetencyPeriod &&
                        (c.Status == "APPROVED" || c.Status == "PENDING"))
            .ToListAsync(cancellationToken);

        if (!entries.Any())
        {
            throw new InvalidOperationException("Não existem comissões elegíveis para liquidação nesta competência.");
        }

        var totalNet = entries.Sum(e => e.NetCommissionAmount);

        var settlement = new CommissionSettlement
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            BranchId = request.BranchId,
            SellerId = request.SellerId,
            CompetencyPeriod = request.CompetencyPeriod,
            TotalAmount = totalNet,
            Status = "PAID",
            PaidAt = DateTimeOffset.UtcNow,
            PaymentReference = request.PaymentReference ?? $"LIQ-{request.CompetencyPeriod}-{Guid.NewGuid().ToString()[..6].ToUpper()}",
            Version = 1
        };

        _context.CommissionSettlements.Add(settlement);

        foreach (var entry in entries)
        {
            entry.Status = "PAID";
            entry.PaidAmount = entry.NetCommissionAmount;
            entry.Version++;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return settlement.Id;
    }
}

