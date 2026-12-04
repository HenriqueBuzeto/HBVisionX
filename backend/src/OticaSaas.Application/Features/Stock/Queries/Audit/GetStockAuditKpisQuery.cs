using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Audit;

public class GetStockAuditKpisQuery : IRequest<StockAuditKpisDto>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public DateTimeOffset? StartDate { get; set; }
    public DateTimeOffset? EndDate { get; set; }
}

public class GetStockAuditKpisQueryHandler : IRequestHandler<GetStockAuditKpisQuery, StockAuditKpisDto>
{
    private readonly AppDbContext _dbContext;

    public GetStockAuditKpisQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<StockAuditKpisDto> Handle(GetStockAuditKpisQuery request, CancellationToken cancellationToken)
    {
        var start = request.StartDate ?? DateTimeOffset.UtcNow.AddDays(-30);
        var end = request.EndDate ?? DateTimeOffset.UtcNow;

        var movementsQuery = _dbContext.StockMovements
            .AsNoTracking()
            .Where(m => m.TenantId == request.TenantId && m.CreatedAt >= start && m.CreatedAt <= end);

        if (request.BranchId.HasValue)
        {
            movementsQuery = movementsQuery.Where(m => m.BranchId == request.BranchId.Value);
        }

        var totalEvents = await movementsQuery.CountAsync(cancellationToken);

        var critical = await movementsQuery.CountAsync(m => 
            m.MovementType == StockMovementTypes.ManualAdjustmentOut ||
            m.MovementType == StockMovementTypes.InventoryLoss ||
            m.MovementType == StockMovementTypes.TransferReversal ||
            m.ReversalOfMovementId != null, cancellationToken);

        var adjustments = await movementsQuery.CountAsync(m => 
            m.MovementType == StockMovementTypes.ManualAdjustmentIn ||
            m.MovementType == StockMovementTypes.ManualAdjustmentOut ||
            m.MovementType == StockMovementTypes.InventoryGain ||
            m.MovementType == StockMovementTypes.InventoryLoss, cancellationToken);

        var reversals = await movementsQuery.CountAsync(m => m.ReversalOfMovementId != null, cancellationToken);

        // Aprovações de Transferências / Inventários auditadas
        var approvals = await _dbContext.StockTransfers
            .AsNoTracking()
            .Where(t => t.TenantId == request.TenantId && t.ApprovedAt >= start && t.ApprovedAt <= end)
            .CountAsync(cancellationToken);

        // Eventos de integridade
        var integrity = critical + reversals;

        return new StockAuditKpisDto(
            totalEvents,
            critical,
            approvals,
            reversals,
            adjustments,
            integrity
        );
    }
}
