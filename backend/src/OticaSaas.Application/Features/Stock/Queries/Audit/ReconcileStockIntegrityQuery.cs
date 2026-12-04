using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Audit;

public class ReconcileStockIntegrityQuery : IRequest<List<StockIntegrityReconciliationDto>>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? ProductId { get; set; }
}

public class ReconcileStockIntegrityQueryHandler : IRequestHandler<ReconcileStockIntegrityQuery, List<StockIntegrityReconciliationDto>>
{
    private readonly AppDbContext _dbContext;

    public ReconcileStockIntegrityQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<StockIntegrityReconciliationDto>> Handle(ReconcileStockIntegrityQuery request, CancellationToken cancellationToken)
    {
        // 1. Filiais do tenant
        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == request.TenantId && b.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var targetBranches = request.BranchId.HasValue
            ? branches.Where(b => b.Id == request.BranchId.Value).ToList()
            : branches;

        var targetBranchIds = targetBranches.Select(b => b.Id).ToList();
        var branchesMap = targetBranches.ToDictionary(b => b.Id, b => b.Name);

        // 2. Saldos em StockBalance
        var balancesQuery = _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Product)
            .Where(sb => sb.TenantId == request.TenantId &&
                         targetBranchIds.Contains(sb.BranchId) &&
                         sb.Product != null && sb.Product.StockControl && sb.Product.DeletedAt == null);

        if (request.ProductId.HasValue)
            balancesQuery = balancesQuery.Where(sb => sb.ProductId == request.ProductId.Value);

        var balances = await balancesQuery.Take(250).ToListAsync(cancellationToken);
        if (balances.Count == 0) return new List<StockIntegrityReconciliationDto>();

        var productIds = balances.Select(b => b.ProductId).Distinct().ToList();

        // 3. Soma das deltas físicas históricas de cada produto no Ledger (StockMovements)
        var ledgerSums = await _dbContext.StockMovements
            .AsNoTracking()
            .Where(m => m.TenantId == request.TenantId &&
                         targetBranchIds.Contains(m.BranchId) &&
                         productIds.Contains(m.ProductId) &&
                         m.Status == "posted")
            .GroupBy(m => new { m.BranchId, m.ProductId })
            .Select(g => new {
                g.Key.BranchId,
                g.Key.ProductId,
                TotalPhysicalDelta = g.Sum(x => x.PhysicalDelta)
            })
            .ToListAsync(cancellationToken);

        var ledgerSumsMap = ledgerSums.ToDictionary(x => (x.BranchId, x.ProductId), x => x.TotalPhysicalDelta);

        // 4. Reservas ativas registradas em StockReservation
        var activeReservations = await _dbContext.StockReservations
            .AsNoTracking()
            .Where(r => r.TenantId == request.TenantId &&
                         targetBranchIds.Contains(r.BranchId) &&
                         productIds.Contains(r.ProductId) &&
                         r.Status == "RESERVED" &&
                         r.ExpiresAt > DateTimeOffset.UtcNow)
            .GroupBy(r => new { r.BranchId, r.ProductId })
            .Select(g => new {
                g.Key.BranchId,
                g.Key.ProductId,
                TotalReserved = g.Sum(x => x.Quantity)
            })
            .ToListAsync(cancellationToken);

        var reservationsMap = activeReservations.ToDictionary(x => (x.BranchId, x.ProductId), x => x.TotalReserved);

        // 5. Transferências ativas em trânsito (Origem despachada vs Destino ainda não recebido)
        var inTransitItems = await _dbContext.StockTransferItems
            .AsNoTracking()
            .Include(ti => ti.StockTransfer)
            .Where(ti => ti.StockTransfer.TenantId == request.TenantId &&
                         productIds.Contains(ti.ProductId) &&
                         (ti.StockTransfer.Status == "DISPATCHED" || ti.StockTransfer.Status == "IN_TRANSIT" || ti.StockTransfer.Status == "PARTIALLY_RECEIVED"))
            .Select(ti => new {
                ti.StockTransfer.OriginBranchId,
                ti.StockTransfer.DestinationBranchId,
                ti.ProductId,
                InTransitQuantity = ti.DispatchedQuantity - ti.ReceivedQuantity
            })
            .ToListAsync(cancellationToken);

        // Mapas de trânsito
        var transitOutMap = inTransitItems
            .GroupBy(x => (x.OriginBranchId, x.ProductId))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.InTransitQuantity));

        var transitInMap = inTransitItems
            .GroupBy(x => (x.DestinationBranchId, x.ProductId))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.InTransitQuantity));

        // 6. Condicionais ativas em poder do cliente
        var conditionalOutItems = await _dbContext.OpticalConditionalItems
            .AsNoTracking()
            .Include(ci => ci.OpticalConditional)
            .Where(ci => ci.OpticalConditional.TenantId == request.TenantId &&
                         targetBranchIds.Contains(ci.OpticalConditional.BranchId) &&
                         productIds.Contains(ci.ProductId) &&
                         (ci.OpticalConditional.Status == ConditionalConstants.StatusOutWithCustomer ||
                          ci.OpticalConditional.Status == ConditionalConstants.StatusPartiallyReturned ||
                          ci.OpticalConditional.Status == ConditionalConstants.StatusAwaitingReturn))
            .GroupBy(ci => new { ci.OpticalConditional.BranchId, ci.ProductId })
            .Select(g => new {
                g.Key.BranchId,
                g.Key.ProductId,
                OutWithCustomer = g.Sum(x => x.DeliveredQuantity - x.ReturnedQuantity - x.ConvertedQuantity)
            })
            .ToListAsync(cancellationToken);

        var conditionalOutMap = conditionalOutItems.ToDictionary(x => (x.BranchId, x.ProductId), x => x.OutWithCustomer);

        // 7. Consignações ativas em custódia ou remetidas
        var consignmentItems = await _dbContext.ConsignmentAgreementItems
            .AsNoTracking()
            .Include(c => c.ConsignmentAgreement)
            .Where(c => c.ConsignmentAgreement.TenantId == request.TenantId &&
                        targetBranchIds.Contains(c.ConsignmentAgreement.BranchId) &&
                        productIds.Contains(c.ProductId) &&
                        c.ConsignmentAgreement.Status == "ACTIVE")
            .Select(c => new {
                c.ConsignmentAgreement.BranchId,
                c.ConsignmentAgreement.Modality,
                c.ProductId,
                ActiveCustody = c.ReceivedOrShippedQuantity - c.SoldQuantity - c.ReturnedQuantity
            })
            .ToListAsync(cancellationToken);

        var consignmentInboundMap = consignmentItems
            .Where(c => c.Modality == "INBOUND_CONSIGNMENT")
            .GroupBy(c => (c.BranchId, c.ProductId))
            .ToDictionary(g => g.Key, g => g.Sum(c => c.ActiveCustody));

        var consignmentOutboundMap = consignmentItems
            .Where(c => c.Modality == "OUTBOUND_CONSIGNMENT")
            .GroupBy(c => (c.BranchId, c.ProductId))
            .ToDictionary(g => g.Key, g => g.Sum(c => c.ActiveCustody));

        var result = new List<StockIntegrityReconciliationDto>();

        foreach (var bal in balances)
        {
            var branchName = branchesMap.TryGetValue(bal.BranchId, out var bName) ? bName : "Filial";
            var prod = bal.Product!;

            // Saldo pelo Ledger
            ledgerSumsMap.TryGetValue((bal.BranchId, bal.ProductId), out var ledgerPhysical);

            // Reservas ativas
            reservationsMap.TryGetValue((bal.BranchId, bal.ProductId), out var activeResSum);

            // Trânsito, Condicional e Consignação
            transitInMap.TryGetValue((bal.BranchId, bal.ProductId), out var transitInQty);
            transitOutMap.TryGetValue((bal.BranchId, bal.ProductId), out var transitOutQty);
            conditionalOutMap.TryGetValue((bal.BranchId, bal.ProductId), out var conditionalOutQty);
            consignmentInboundMap.TryGetValue((bal.BranchId, bal.ProductId), out var consignmentInQty);
            consignmentOutboundMap.TryGetValue((bal.BranchId, bal.ProductId), out var consignmentOutQty);

            var diffPhysical = bal.PhysicalQuantity - ledgerPhysical;
            var diffReserved = bal.ReservedQuantity - activeResSum;

            var hasDiscrepancy = Math.Abs(diffPhysical) > 0.0001m || Math.Abs(diffReserved) > 0.0001m;

            string diagnosis;
            string recommendedAction;

            if (!hasDiscrepancy)
            {
                var extraInfo = new List<string>();
                if (transitInQty > 0) extraInfo.Add($"{transitInQty} un em trânsito (a receber)");
                if (conditionalOutQty > 0) extraInfo.Add($"{conditionalOutQty} un em condicional com clientes");
                if (consignmentInQty > 0) extraInfo.Add($"{consignmentInQty} un de terceiros em custódia");

                if (extraInfo.Count > 0)
                {
                    diagnosis = $"Saldo físico e reservas conciliados. Posições dimensionais ativas: {string.Join(", ", extraInfo)}.";
                }
                else
                {
                    diagnosis = "Saldo perfeitamente reconciliado com o Ledger e reservas ativas.";
                }
                recommendedAction = "Nenhuma ação necessária. Integridade verificada.";
            }
            else if (Math.Abs(diffPhysical) > 0.0001m && Math.Abs(diffReserved) > 0.0001m)
            {
                diagnosis = $"Divergência dupla: Saldo físico diverge em {diffPhysical:G} un do Ledger. Reservas divergem em {diffReserved:G} un.";
                recommendedAction = "Emitir inventário de contagem física para apurar o estoque real e auditar reservas ativas.";
            }
            else if (Math.Abs(diffPhysical) > 0.0001m)
            {
                diagnosis = $"Divergência física: StockBalance ({bal.PhysicalQuantity:G} un) ≠ Ledger ({ledgerPhysical:G} un). Diferença: {diffPhysical:G} un.";
                recommendedAction = "Verificar movimentações pendentes de postagem ou abrir processo de auditoria de ajuste formal.";
            }
            else
            {
                diagnosis = $"Divergência de reserva: Reservas retidas ({bal.ReservedQuantity:G} un) ≠ Reservas ativas ({activeResSum:G} un). Diferença: {diffReserved:G} un.";
                recommendedAction = "Executar rotina de expiração/liberação de reservas órfãs.";
            }

            result.Add(new StockIntegrityReconciliationDto(
                bal.ProductId,
                prod.Name,
                prod.Sku,
                bal.BranchId,
                branchName,
                bal.PhysicalQuantity,
                ledgerPhysical,
                diffPhysical,
                bal.ReservedQuantity,
                activeResSum,
                diffReserved,
                hasDiscrepancy,
                diagnosis,
                recommendedAction
            ));
        }

        return result.OrderByDescending(r => r.HasDiscrepancy).ThenBy(r => r.ProductName).ToList();
    }
}
