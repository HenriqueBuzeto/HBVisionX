using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Features.Stock.Queries.Alerts;

public class GetStockAlertsQueryHandler : IRequestHandler<GetStockAlertsQuery, List<StockAlertDto>>
{
    private readonly AppDbContext _context;

    public GetStockAlertsQueryHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<StockAlertDto>> Handle(GetStockAlertsQuery request, CancellationToken cancellationToken)
    {
        var alerts = new List<StockAlertDto>();
        var now = DateTimeOffset.UtcNow;

        // 1. INVENTORY_REVIEW_PENDING
        var pendingReviewInventories = await _context.StockInventories
            .Where(x => x.TenantId == request.TenantId 
                     && (!request.BranchId.HasValue || x.BranchId == request.BranchId)
                     && (x.Status == "REVIEW" || x.Status == "RECOUNT_REQUIRED"))
            .Select(x => new { x.Id, x.InventoryNumber, x.Status })
            .ToListAsync(cancellationToken);

        foreach (var inv in pendingReviewInventories)
        {
            alerts.Add(new StockAlertDto
            {
                AlertType = inv.Status == "REVIEW" ? "INVENTORY_REVIEW_PENDING" : "INVENTORY_RECOUNT_PENDING",
                Severity = "WARNING",
                Message = $"Inventário {inv.InventoryNumber} requer {(inv.Status == "REVIEW" ? "revisão" : "recontagem")}.",
                ReferenceId = inv.Id,
                ReferenceType = "INVENTORY"
            });
        }

        // 2. INVENTORY_OVERDUE (Only based on explicit PlannedDate in the past for Planned status)
        var overdueInventories = await _context.StockInventories
            .Where(x => x.TenantId == request.TenantId
                     && (!request.BranchId.HasValue || x.BranchId == request.BranchId)
                     && x.Status == "PLANNED"
                     && x.PlannedDate.HasValue
                     && x.PlannedDate < now)
            .Select(x => new { x.Id, x.InventoryNumber, x.PlannedDate })
            .ToListAsync(cancellationToken);

        foreach (var inv in overdueInventories)
        {
            alerts.Add(new StockAlertDto
            {
                AlertType = "INVENTORY_OVERDUE",
                Severity = "HIGH",
                Message = $"Inventário planejado {inv.InventoryNumber} está atrasado (Planejado para: {inv.PlannedDate:dd/MM/yyyy}).",
                ReferenceId = inv.Id,
                ReferenceType = "INVENTORY"
            });
        }

        // 3. RESERVATION_EXPIRED_NOT_RELEASED
        var expiredReservations = await _context.StockReservations
            .Where(x => x.TenantId == request.TenantId
                     && (!request.BranchId.HasValue || x.BranchId == request.BranchId)
                     && x.Status == "RESERVED"
                     && x.ExpiresAt < now)
            .Select(x => new { x.Id, x.Quantity, x.ProductId }) // In real app, aggregate count
            .ToListAsync(cancellationToken);

        if (expiredReservations.Any())
        {
            alerts.Add(new StockAlertDto
            {
                AlertType = "RESERVATION_EXPIRED_NOT_RELEASED",
                Severity = "WARNING",
                Message = $"Existem {expiredReservations.Count} reservas expiradas aguardando liberação."
            });
        }

        // 4. TRANSFER_IN_TRANSIT_TOO_LONG (Threshold: 7 days as a default policy for now)
        var thresholdDate = now.AddDays(-7);
        var delayedTransfers = await _context.StockTransfers
            .Where(x => x.TenantId == request.TenantId
                     && (!request.BranchId.HasValue || x.OriginBranchId == request.BranchId || x.DestinationBranchId == request.BranchId)
                     && x.Status == "DISPATCHED"
                     && x.CreatedAt < thresholdDate)
            .Select(x => new { x.Id, x.TransferNumber, x.CreatedAt })
            .ToListAsync(cancellationToken);

        foreach (var tr in delayedTransfers)
        {
            alerts.Add(new StockAlertDto
            {
                AlertType = "TRANSFER_IN_TRANSIT_TOO_LONG",
                Severity = "WARNING",
                Message = $"Transferência {tr.TransferNumber} está em trânsito há mais de 7 dias.",
                ReferenceId = tr.Id,
                ReferenceType = "TRANSFER"
            });
        }

        // 5. NEGATIVE_STOCK and LOW_STOCK
        var stockBalances = await _context.StockBalances
            .Include(sb => sb.Product)
            .Where(sb => sb.TenantId == request.TenantId
                      && (!request.BranchId.HasValue || sb.BranchId == request.BranchId)
                      && sb.Product != null && sb.Product.StockControl == true)
            .GroupBy(sb => sb.ProductId)
            .Select(g => new {
                ProductId = g.Key,
                Product = g.FirstOrDefault().Product,
                TotalPhysical = g.Sum(sb => sb.PhysicalQuantity)
            })
            .ToListAsync(cancellationToken);

        foreach (var item in stockBalances)
        {
            if (item.TotalPhysical < 0)
            {
                alerts.Add(new StockAlertDto
                {
                    AlertType = "NEGATIVE_STOCK",
                    Severity = "CRITICAL",
                    Message = $"Produto {item.Product.Name} ({item.Product.Sku}) está com estoque negativo ({item.TotalPhysical}).",
                    ReferenceId = item.ProductId,
                    ReferenceType = "PRODUCT"
                });
            }
            else
            {
                decimal minStock = 0m;
                if (!string.IsNullOrEmpty(item.Product.Attributes))
                {
                    try
                    {
                        var attrs = System.Text.Json.JsonDocument.Parse(item.Product.Attributes);
                        if (attrs.RootElement.TryGetProperty("minStock", out var minStockProp))
                        {
                            minStock = minStockProp.ValueKind == System.Text.Json.JsonValueKind.Number 
                                ? minStockProp.GetDecimal() 
                                : decimal.Parse(minStockProp.GetString() ?? "0");
                        }
                    }
                    catch { /* ignore parse error */ }
                }

                if (minStock > 0 && item.TotalPhysical < minStock)
                {
                    alerts.Add(new StockAlertDto
                    {
                        AlertType = "LOW_STOCK",
                        Severity = "HIGH",
                        Message = $"Produto {item.Product.Name} ({item.Product.Sku}) está abaixo do mínimo (Atual: {item.TotalPhysical}, Mínimo: {minStock}).",
                        ReferenceId = item.ProductId,
                        ReferenceType = "PRODUCT"
                    });
                }
            }
        }

        return alerts;
    }
}
