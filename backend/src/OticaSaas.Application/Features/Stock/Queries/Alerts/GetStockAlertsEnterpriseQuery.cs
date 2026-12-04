using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.DTOs.Inventory;
using OticaSaas.Domain.Constants;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Alerts;

public class GetStockAlertsEnterpriseQuery : IRequest<List<StockAlertItemDto>>
{
    public Guid TenantId { get; set; }
    public Guid? BranchId { get; set; }
    public string? Category { get; set; }
    public string? Severity { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
}

public class GetStockAlertsEnterpriseQueryHandler : IRequestHandler<GetStockAlertsEnterpriseQuery, List<StockAlertItemDto>>
{
    private readonly AppDbContext _dbContext;

    public GetStockAlertsEnterpriseQueryHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<StockAlertItemDto>> Handle(GetStockAlertsEnterpriseQuery request, CancellationToken cancellationToken)
    {
        var alerts = new List<StockAlertItemDto>();
        var now = DateTimeOffset.UtcNow;

        // 1. Obter filiais ativas do tenant
        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == request.TenantId && b.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var targetBranches = request.BranchId.HasValue
            ? branches.Where(b => b.Id == request.BranchId.Value).ToList()
            : branches;

        var targetBranchIds = targetBranches.Select(b => b.Id).ToList();
        var branchesMap = targetBranches.ToDictionary(b => b.Id, b => b.Name);

        // =========================================================================
        // A. ALERTAS DE ESTOQUE (Mínimo, Ruptura, Negativo, Excesso)
        // =========================================================================
        var balances = await _dbContext.StockBalances
            .AsNoTracking()
            .Include(sb => sb.Product)
            .Where(sb => sb.TenantId == request.TenantId &&
                         targetBranchIds.Contains(sb.BranchId) &&
                         sb.Product != null && sb.Product.StockControl && sb.Product.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var policies = await _dbContext.ReplenishmentPolicies
            .AsNoTracking()
            .Where(p => p.TenantId == request.TenantId && targetBranchIds.Contains(p.BranchId))
            .ToListAsync(cancellationToken);

        var policiesMap = policies.GroupBy(p => (p.ProductId, p.BranchId)).ToDictionary(g => g.Key, g => g.First());

        foreach (var bal in balances)
        {
            var branchName = branchesMap.TryGetValue(bal.BranchId, out var bName) ? bName : "Filial";
            var prod = bal.Product!;
            var available = Math.Max(0m, bal.PhysicalQuantity - bal.ReservedQuantity - bal.BlockedQuantity - bal.QuarantineQuantity);

            policiesMap.TryGetValue((bal.ProductId, bal.BranchId), out var policy);
            var minStock = policy?.MinimumStock ?? 0m;
            var maxStock = policy?.MaximumStock ?? 0m;

            // 1. Estoque Negativo (Crítico)
            if (bal.PhysicalQuantity < 0)
            {
                alerts.Add(new StockAlertItemDto(
                    $"ALT-NEG-{bal.BranchId}-{bal.ProductId}",
                    request.TenantId,
                    bal.BranchId,
                    branchName,
                    bal.ProductId,
                    prod.Name,
                    prod.Sku,
                    StockAlertConstants.CategoryStock,
                    StockAlertConstants.TypeStockNegative,
                    StockAlertConstants.SeverityCritical,
                    "Estoque Físico Negativo",
                    $"O produto {prod.Name} ({prod.Sku}) apresenta saldo físico negativo ({bal.PhysicalQuantity} un). Requer contagem e ajuste imediato.",
                    StockAlertConstants.StatusOpen,
                    "Realizar contagem física e registrar ajuste de regularização com justificativa oficial.",
                    bal.Id,
                    "STOCK_BALANCE",
                    prod.Sku,
                    bal.UpdatedAt != default ? bal.UpdatedAt : bal.CreatedAt,
                    null, null, null, null, null, null
                ));
            }
            // 2. Ruptura de Estoque (Alto)
            else if (bal.PhysicalQuantity == 0 && minStock > 0)
            {
                alerts.Add(new StockAlertItemDto(
                    $"ALT-RUP-{bal.BranchId}-{bal.ProductId}",
                    request.TenantId,
                    bal.BranchId,
                    branchName,
                    bal.ProductId,
                    prod.Name,
                    prod.Sku,
                    StockAlertConstants.CategoryStock,
                    StockAlertConstants.TypeStockout,
                    StockAlertConstants.SeverityHigh,
                    "Ruptura de Estoque (Saldo Zero)",
                    $"O produto {prod.Name} ({prod.Sku}) está zerado na filial, com política de estoque mínimo de {minStock} un.",
                    StockAlertConstants.StatusOpen,
                    "Emitir pedido de reposição ou solicitar remanejamento de filial com excesso.",
                    bal.ProductId,
                    "PRODUCT",
                    prod.Sku,
                    bal.UpdatedAt != default ? bal.UpdatedAt : bal.CreatedAt,
                    null, null, null, null, null, null
                ));
            }
            // 3. Abaixo do Mínimo (Médio)
            else if (available < minStock && minStock > 0)
            {
                alerts.Add(new StockAlertItemDto(
                    $"ALT-MIN-{bal.BranchId}-{bal.ProductId}",
                    request.TenantId,
                    bal.BranchId,
                    branchName,
                    bal.ProductId,
                    prod.Name,
                    prod.Sku,
                    StockAlertConstants.CategoryStock,
                    StockAlertConstants.TypeStockBelowMinimum,
                    StockAlertConstants.SeverityMedium,
                    "Estoque Abaixo do Mínimo",
                    $"Disponível de {available} un inferior ao mínimo configurado ({minStock} un).",
                    StockAlertConstants.StatusOpen,
                    "Avaliar sugestão de compra ou transferência no módulo de Reposição.",
                    bal.ProductId,
                    "PRODUCT",
                    prod.Sku,
                    bal.UpdatedAt != default ? bal.UpdatedAt : bal.CreatedAt,
                    null, null, null, null, null, null
                ));
            }
            // 4. Estoque Excessivo (Baixo)
            else if (maxStock > 0 && available > maxStock)
            {
                var excess = available - maxStock;
                alerts.Add(new StockAlertItemDto(
                    $"ALT-EXC-{bal.BranchId}-{bal.ProductId}",
                    request.TenantId,
                    bal.BranchId,
                    branchName,
                    bal.ProductId,
                    prod.Name,
                    prod.Sku,
                    StockAlertConstants.CategoryStock,
                    StockAlertConstants.TypeStockExcess,
                    StockAlertConstants.SeverityLow,
                    "Excesso de Estoque em Loja",
                    $"Estoque disponível ({available} un) ultrapassa o teto máximo de {maxStock} un em +{excess} un.",
                    StockAlertConstants.StatusOpen,
                    "Verificar oportunidade de remanejamento para filiais deficitárias no módulo de Produtos Parados.",
                    bal.ProductId,
                    "PRODUCT",
                    prod.Sku,
                    bal.UpdatedAt != default ? bal.UpdatedAt : bal.CreatedAt,
                    null, null, null, null, null, null
                ));
            }
        }

        // =========================================================================
        // B. ALERTAS DE TRANSFERÊNCIAS (Em trânsito além do prazo / Discrepâncias)
        // =========================================================================
        var delayedThreshold = now.AddDays(-5); // 5 dias em trânsito
        var transfers = await _dbContext.StockTransfers
            .AsNoTracking()
            .Where(t => t.TenantId == request.TenantId &&
                        (targetBranchIds.Contains(t.OriginBranchId) || targetBranchIds.Contains(t.DestinationBranchId)) &&
                        (t.Status == StockTransferConstants.StatusDispatched ||
                         t.Status == StockTransferConstants.StatusInTransit ||
                         t.Status == StockTransferConstants.StatusReceiptDiscrepancy ||
                         t.Status == StockTransferConstants.StatusException))
            .ToListAsync(cancellationToken);

        foreach (var tr in transfers)
        {
            var branchName = branchesMap.TryGetValue(tr.DestinationBranchId, out var dName) ? dName : "Filial Destino";

            if (tr.Status == StockTransferConstants.StatusReceiptDiscrepancy || tr.Status == StockTransferConstants.StatusException)
            {
                alerts.Add(new StockAlertItemDto(
                    $"ALT-TR-DISC-{tr.Id}",
                    request.TenantId,
                    tr.DestinationBranchId,
                    branchName,
                    null, null, null,
                    StockAlertConstants.CategoryTransfer,
                    StockAlertConstants.TypeTransferDiscrepancy,
                    StockAlertConstants.SeverityCritical,
                    $"Divergência na Conferência: {tr.TransferNumber}",
                    $"A transferência {tr.TransferNumber} foi recebida com divergência física ou avaria reportada.",
                    StockAlertConstants.StatusOpen,
                    "Acessar a transferência oficial e aprovar ou estornar a divergência de recebimento.",
                    tr.Id,
                    "STOCK_TRANSFER",
                    tr.TransferNumber,
                    tr.UpdatedAt != default ? tr.UpdatedAt : tr.CreatedAt,
                    null, null, null, null, null, null
                ));
            }
            else if (tr.DispatchedAt.HasValue && tr.DispatchedAt.Value < delayedThreshold)
            {
                var daysInTransit = (int)(now - tr.DispatchedAt.Value).TotalDays;
                alerts.Add(new StockAlertItemDto(
                    $"ALT-TR-DELAY-{tr.Id}",
                    request.TenantId,
                    tr.DestinationBranchId,
                    branchName,
                    null, null, null,
                    StockAlertConstants.CategoryTransfer,
                    StockAlertConstants.TypeTransferInTransitTooLong,
                    StockAlertConstants.SeverityHigh,
                    $"Mercadoria em Trânsito Atrasada: {tr.TransferNumber}",
                    $"Transferência despachada há {daysInTransit} dias e ainda não confirmada pelo destino.",
                    StockAlertConstants.StatusOpen,
                    "Cobrar confirmação de recebimento ou acionar a transportadora/logística.",
                    tr.Id,
                    "STOCK_TRANSFER",
                    tr.TransferNumber,
                    tr.DispatchedAt.Value,
                    null, null, null, null, null, null
                ));
            }
        }

        // =========================================================================
        // C. ALERTAS DE CONDICIONAL ÓPTICA (Vencidas / Prazo Fiscal Crítico)
        // =========================================================================
        var conditionals = await _dbContext.OpticalConditionals
            .AsNoTracking()
            .Include(c => c.Customer)
            .Where(c => c.TenantId == request.TenantId &&
                        targetBranchIds.Contains(c.BranchId) &&
                        (c.Status == ConditionalConstants.StatusOutWithCustomer ||
                         c.Status == ConditionalConstants.StatusPartiallyReturned))
            .ToListAsync(cancellationToken);

        foreach (var cond in conditionals)
        {
            var branchName = branchesMap.TryGetValue(cond.BranchId, out var bName) ? bName : "Filial";
            var customerName = cond.Customer?.Name ?? "Cliente";

            // Prazo comercial vencido
            if (cond.DueDate < now)
            {
                var daysOverdue = (int)(now - cond.DueDate).TotalDays;
                var severity = daysOverdue > 7 ? StockAlertConstants.SeverityCritical : StockAlertConstants.SeverityHigh;

                alerts.Add(new StockAlertItemDto(
                    $"ALT-COND-OVER-{cond.Id}",
                    request.TenantId,
                    cond.BranchId,
                    branchName,
                    null, null, null,
                    StockAlertConstants.CategoryConditional,
                    StockAlertConstants.TypeConditionalOverdue,
                    severity,
                    $"Condicional Vencida: {cond.ConditionalNumber}",
                    $"Condicional com {customerName} venceu há {daysOverdue} dias sem retorno ou conversão em venda.",
                    StockAlertConstants.StatusOpen,
                    "Contatar cliente para agendamento de devolução ou emitir venda dos itens retidos.",
                    cond.Id,
                    "OPTICAL_CONDITIONAL",
                    cond.ConditionalNumber,
                    cond.DueDate,
                    null, null, null, null, null, null
                ));
            }

            // Prazo fiscal crítico (Art. 319 RICMS/SP - 60 dias)
            if (cond.FiscalDueDate.HasValue && cond.FiscalDueDate.Value < now.AddDays(7))
            {
                alerts.Add(new StockAlertItemDto(
                    $"ALT-COND-FISC-{cond.Id}",
                    request.TenantId,
                    cond.BranchId,
                    branchName,
                    null, null, null,
                    StockAlertConstants.CategoryConditional,
                    StockAlertConstants.TypeConditionalFiscalCritical,
                    StockAlertConstants.SeverityCritical,
                    $"Prazo Fiscal de Demonstração Expirando: {cond.ConditionalNumber}",
                    $"Restam menos de 7 dias para o vencimento do prazo fiscal de suspensão de ICMS.",
                    StockAlertConstants.StatusOpen,
                    "Exigir encerramento da condicional ou emitir NF-e de retorno simbólico.",
                    cond.Id,
                    "OPTICAL_CONDITIONAL",
                    cond.ConditionalNumber,
                    cond.FiscalDueDate.Value,
                    null, null, null, null, null, null
                ));
            }
        }

        // =========================================================================
        // D. ALERTAS DE CONSIGNAÇÃO MERCANTIL (Vencimento / Acerto Pendente)
        // =========================================================================
        var consignments = await _dbContext.ConsignmentAgreements
            .AsNoTracking()
            .Include(c => c.Supplier)
            .Where(c => c.TenantId == request.TenantId &&
                        targetBranchIds.Contains(c.BranchId) &&
                        c.Status == ConsignmentConstants.StatusActive)
            .ToListAsync(cancellationToken);

        foreach (var csg in consignments)
        {
            var branchName = branchesMap.TryGetValue(csg.BranchId, out var bName) ? bName : "Filial";
            var partnerName = csg.Supplier?.Name ?? "Consignante";

            if (csg.EndDate.HasValue && csg.EndDate.Value < now.AddDays(15))
            {
                var isOverdue = csg.EndDate.Value < now;
                alerts.Add(new StockAlertItemDto(
                    $"ALT-CSG-EXP-{csg.Id}",
                    request.TenantId,
                    csg.BranchId,
                    branchName,
                    null, null, null,
                    StockAlertConstants.CategoryConsignment,
                    StockAlertConstants.TypeConsignmentExpiring,
                    isOverdue ? StockAlertConstants.SeverityCritical : StockAlertConstants.SeverityMedium,
                    isOverdue ? $"Contrato de Consignação Vencido: {csg.AgreementNumber}" : $"Consignação Próxima do Fim: {csg.AgreementNumber}",
                    $"Acordo de consignação com {partnerName} encerra em {csg.EndDate.Value:dd/MM/yyyy}.",
                    StockAlertConstants.StatusOpen,
                    "Realizar acerto financeiro das vendas e proceder à devolução dos itens remanescentes.",
                    csg.Id,
                    "CONSIGNMENT_AGREEMENT",
                    csg.AgreementNumber,
                    csg.EndDate.Value,
                    null, null, null, null, null, null
                ));
            }
        }

        // =========================================================================
        // E. ALERTAS DE INVENTÁRIO (Revisão e Divergências Pendentes)
        // =========================================================================
        var inventories = await _dbContext.StockInventories
            .AsNoTracking()
            .Where(i => i.TenantId == request.TenantId &&
                        targetBranchIds.Contains(i.BranchId) &&
                        (i.Status == "REVIEW" || i.Status == "RECOUNT_REQUIRED" || i.Status == "PLANNED"))
            .ToListAsync(cancellationToken);

        foreach (var inv in inventories)
        {
            var branchName = branchesMap.TryGetValue(inv.BranchId, out var bName) ? bName : "Filial";

            if (inv.Status == "REVIEW" || inv.Status == "RECOUNT_REQUIRED")
            {
                alerts.Add(new StockAlertItemDto(
                    $"ALT-INV-REV-{inv.Id}",
                    request.TenantId,
                    inv.BranchId,
                    branchName,
                    null, null, null,
                    StockAlertConstants.CategoryInventory,
                    inv.Status == "REVIEW" ? StockAlertConstants.TypeInventoryApprovalPending : StockAlertConstants.TypeInventoryRecountNeeded,
                    StockAlertConstants.SeverityHigh,
                    $"Inventário Aguardando Aprovação: {inv.InventoryNumber}",
                    $"Inventário com contagem concluída aguardando homologação ou recontagem de divergências.",
                    StockAlertConstants.StatusOpen,
                    "Acessar o inventário, analisar divergências e aprovar lançamento de ajustes no Ledger.",
                    inv.Id,
                    "STOCK_INVENTORY",
                    inv.InventoryNumber,
                    inv.UpdatedAt != default ? inv.UpdatedAt : inv.CreatedAt,
                    null, null, null, null, null, null
                ));
            }
            else if (inv.Status == "PLANNED" && inv.PlannedDate.HasValue && inv.PlannedDate.Value < now)
            {
                alerts.Add(new StockAlertItemDto(
                    $"ALT-INV-OVER-{inv.Id}",
                    request.TenantId,
                    inv.BranchId,
                    branchName,
                    null, null, null,
                    StockAlertConstants.CategoryInventory,
                    StockAlertConstants.TypeInventoryCountOverdue,
                    StockAlertConstants.SeverityMedium,
                    $"Contagem Planejada Atrasada: {inv.InventoryNumber}",
                    $"Inventário agendado para {inv.PlannedDate.Value:dd/MM/yyyy} ainda não foi iniciado.",
                    StockAlertConstants.StatusOpen,
                    "Iniciar a contagem física das posições ou reprogramar data no cronograma.",
                    inv.Id,
                    "STOCK_INVENTORY",
                    inv.InventoryNumber,
                    inv.PlannedDate.Value,
                    null, null, null, null, null, null
                ));
            }
        }

        // Filtros opcionais aplicados server-side
        var filtered = alerts.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(request.Category))
            filtered = filtered.Where(a => string.Equals(a.Category, request.Category, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(request.Severity))
            filtered = filtered.Where(a => string.Equals(a.Severity, request.Severity, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(request.Status))
            filtered = filtered.Where(a => string.Equals(a.Status, request.Status, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var s = request.Search.Trim().ToLower();
            filtered = filtered.Where(a => a.Title.ToLower().Contains(s) ||
                                           a.Description.ToLower().Contains(s) ||
                                           (a.ProductName != null && a.ProductName.ToLower().Contains(s)) ||
                                           (a.ProductSku != null && a.ProductSku.ToLower().Contains(s)) ||
                                           (a.ReferenceNumber != null && a.ReferenceNumber.ToLower().Contains(s)));
        }

        // Ordenação por severidade (CRITICAL primeiro) e data
        return filtered
            .OrderBy(a => a.Severity switch
            {
                StockAlertConstants.SeverityCritical => 1,
                StockAlertConstants.SeverityHigh => 2,
                StockAlertConstants.SeverityMedium => 3,
                _ => 4
            })
            .ThenByDescending(a => a.DetectedAt)
            .ToList();
    }
}
