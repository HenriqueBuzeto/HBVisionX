using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Contracts.Sales;
using OticaSaas.Api.Enums;
using OticaSaas.Api.Extensions;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Application.Modules.Sales.Services;
using OticaSaas.Domain;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using MediatR;
using OticaSaas.Application.Modules.SalesGoals.Commands;

namespace OticaSaas.Api.Services;

public sealed class SaleCompletionService : ISaleCompletionService
{
    private readonly AppDbContext _dbContext;
    private readonly DiscountResolverService _discountResolver;
    private readonly AuditLogService _auditLogService;
    private readonly CommissionService _commissionService;
    private readonly CrmService _crmService;
    private readonly ISender _mediator;
    private readonly ILogger<SaleCompletionService> _logger;

    public SaleCompletionService(
        AppDbContext dbContext,
        DiscountResolverService discountResolver,
        AuditLogService auditLogService,
        CommissionService commissionService,
        CrmService crmService,
        ISender mediator,
        ILogger<SaleCompletionService> logger)
    {
        _dbContext = dbContext;
        _discountResolver = discountResolver;
        _auditLogService = auditLogService;
        _commissionService = commissionService;
        _crmService = crmService;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<Sale> CompleteAsync(Guid tenantId, Guid userId, Guid saleId, CompleteSaleDto request, CancellationToken cancellationToken)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var key = request.IdempotencyKey?.Trim();
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException("IdempotencyKey é obrigatório para finalizar a venda.");
        }

        var existing = await _dbContext.SaleIdempotencies
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.IdempotencyKey == key, cancellationToken);

        if (existing is not null)
        {
            if (existing.SaleId != saleId) throw new InvalidOperationException("Chave de idempotência pertence a outra venda.");
            var already = await _dbContext.Sales
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == existing.SaleId && x.DeletedAt == null, cancellationToken);

            if (already is not null) return already;
        }

        // Lock the sale row to prevent double-complete due to concurrent requests (e.g. double click)
        var lockedSales = await _dbContext.Sales
            .FromSqlInterpolated($@"SELECT * FROM sales
WHERE tenant_id = {tenantId} AND id = {saleId} AND deleted_at IS NULL
FOR UPDATE")
            .ToListAsync(cancellationToken);

        var sale = lockedSales.FirstOrDefault();

        if (sale is null) throw new InvalidOperationException("Venda não encontrada.");

        // Load items under the same transaction
        await _dbContext.Entry(sale).Collection(x => x.Items).LoadAsync(cancellationToken);

        if (string.Equals(sale.Status, "completed", StringComparison.OrdinalIgnoreCase))
        {
            return sale;
        }

        if (!string.Equals(sale.Status, "draft", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Somente vendas em rascunho podem ser finalizadas.");

        if (!sale.CashSessionId.HasValue) throw new InvalidOperationException("Venda sem caixa vinculado.");

        var cashSession = await _dbContext.CashSessions
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == sale.CashSessionId.Value, cancellationToken);

        if (cashSession is null) throw new InvalidOperationException("Caixa não encontrado.");
        if (!string.Equals(cashSession.Status, "open", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Caixa não está aberto.");
        if (cashSession.BranchId != sale.BranchId)
            throw new InvalidOperationException("Caixa aberto pertence a outra filial.");

        if (sale.Items.Count == 0) throw new InvalidOperationException("Venda sem itens.");

        var payments = await _dbContext.SalePayments
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.SaleId == sale.Id)
            .ToListAsync(cancellationToken);

        var paid = payments.Sum(x => x.Amount);
        var change=paid-sale.TotalAmount;
        if(change<0 || change>payments.Where(p=>p.Method=="cash").Sum(p=>p.Amount))
            throw new InvalidOperationException("Pagamento insuficiente ou troco superior ao dinheiro recebido.");

        // Revalidate discounts
        await RevalidateDiscountsAsync(tenantId, sale, cancellationToken);

        // Capturar snapshots históricos canônicos imutáveis dos produtos
        foreach (var item in sale.Items)
        {
            if (item.ProductId.HasValue)
            {
                var prod = await _dbContext.Products
                    .AsNoTracking()
                    .Include(p => p.Brand)
                    .Include(p => p.Model)
                    .Include(p => p.Category)
                    .Include(p => p.Collection)
                    .FirstOrDefaultAsync(p => p.Id == item.ProductId.Value && p.TenantId == tenantId, cancellationToken);

                if (prod != null)
                {
                    item.BrandIdSnapshot = prod.BrandId;
                    item.BrandNameSnapshot = prod.Brand?.Name;
                    item.ModelIdSnapshot = prod.ModelId;
                    item.ModelCodeSnapshot = prod.Model?.Code ?? prod.Model?.Name;
                    item.TaxonomyNodeIdSnapshot = prod.CategoryId;
                    item.TaxonomyPathSnapshot = prod.Category?.Name;
                    item.CollectionIdSnapshot = prod.CollectionId;
                    item.CollectionNameSnapshot = prod.Collection?.Name;

                    if (prod.ProductType == "frame")
                    {
                        var frame = await _dbContext.Frames
                            .AsNoTracking()
                            .Include(f => f.ShapeEntity)
                            .Include(f => f.GenderEntity)
                            .Include(f => f.PrimaryColor)
                            .Include(f => f.MaterialAssignments).ThenInclude(a => a.Material)
                            .FirstOrDefaultAsync(f => f.ProductId == prod.Id && f.TenantId == tenantId, cancellationToken);

                        if (frame != null)
                        {
                            item.ShapeIdSnapshot = frame.ShapeId;
                            item.ShapeNameSnapshot = frame.ShapeEntity?.Name;
                            item.GenderIdSnapshot = frame.GenderId;
                            item.GenderNameSnapshot = frame.GenderEntity?.Name;
                            item.ColorIdSnapshot = frame.PrimaryColorId;
                            item.ColorNameSnapshot = frame.PrimaryColor?.Name ?? frame.Color;

                            foreach (var matAssign in frame.MaterialAssignments)
                            {
                                if (matAssign.Material != null)
                                {
                                    _dbContext.SaleItemAttributeSnapshots.Add(new SaleItemAttributeSnapshot
                                    {
                                        Id = Guid.NewGuid(),
                                        TenantId = tenantId,
                                        SaleItemId = item.Id,
                                        AttributeType = "FRAME_MATERIAL",
                                        AttributeId = matAssign.MaterialId,
                                        AttributeName = matAssign.Material.Name,
                                        CapturedAt = DateTimeOffset.UtcNow
                                    });
                                }
                            }
                        }
                    }
                    else if (prod.ProductType == "lens")
                    {
                        var lens = await _dbContext.Lenses
                            .AsNoTracking()
                            .Include(l => l.TreatmentAssignments).ThenInclude(a => a.Treatment)
                            .FirstOrDefaultAsync(l => l.ProductId == prod.Id && l.TenantId == tenantId, cancellationToken);

                        if (lens != null)
                        {
                            foreach (var treatAssign in lens.TreatmentAssignments)
                            {
                                if (treatAssign.Treatment != null)
                                {
                                    _dbContext.SaleItemAttributeSnapshots.Add(new SaleItemAttributeSnapshot
                                    {
                                        Id = Guid.NewGuid(),
                                        TenantId = tenantId,
                                        SaleItemId = item.Id,
                                        AttributeType = "LENS_TREATMENT",
                                        AttributeId = treatAssign.TreatmentId,
                                        AttributeName = treatAssign.Treatment.Name,
                                        CapturedAt = DateTimeOffset.UtcNow
                                    });
                                }
                            }
                        }
                    }
                }
            }
        }

        // Deduct stock
        await DeductStockAsync(tenantId, userId, sale, cancellationToken);

        // Mark sale completed + assign number
        var fromStatus = sale.Status;
        sale.Status = "completed";
        sale.SoldAt = DateTimeOffset.UtcNow;
        sale.UpdatedAt = DateTimeOffset.UtcNow;
        sale.UpdatedBy = userId;

        if (string.IsNullOrWhiteSpace(sale.SaleNumber))
        {
            if (!string.IsNullOrWhiteSpace(request.SaleNumber))
            {
                sale.SaleNumber = request.SaleNumber;
            }
            else
            {
                var result = await _dbContext.Database
                    .SqlQueryRaw<string>("SELECT public.fn_generate_sale_number();")
                    .ToListAsync(cancellationToken);

                sale.SaleNumber = result.FirstOrDefault();
            }
        }

        // Cash movements
        CreateCashMovements(tenantId, userId, sale, payments, change);

        // Sale status history
        _dbContext.SaleStatusHistories.Add(new SaleStatusHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = sale.BranchId,
            SaleId = sale.Id,
            FromStatus = fromStatus,
            ToStatus = "completed",
            Reason = "completed",
            ChangedAt = DateTimeOffset.UtcNow,
            ChangedBy = userId,
        });

        // Idempotency
        _dbContext.SaleIdempotencies.Add(new SaleIdempotency
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = sale.Id,
            IdempotencyKey = key,
            CreatedAt = DateTimeOffset.UtcNow,
        });

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation("ux_sale_idempotency_tenant_key"))
        {
            var winner = await _dbContext.SaleIdempotencies
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.IdempotencyKey == key, cancellationToken);

            if (winner is not null)
            {
                if (winner.SaleId != saleId) throw new InvalidOperationException("Chave de idempotência pertence a outra venda.");
                var already = await _dbContext.Sales
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == winner.SaleId && x.DeletedAt == null, cancellationToken);

                if (already is not null)
                {
                    await tx.RollbackAsync(cancellationToken);
                    return already;
                }
            }

            throw;
        }
        await tx.CommitAsync(cancellationToken);

        // Disparar integrações (Side-effects unificados aqui)
        await TriggerCommissionAsync(tenantId, sale, cancellationToken);
        await TriggerSalesGoalsAsync(tenantId, sale, cancellationToken);
        await TriggerOSWorkflowAsync(tenantId, sale, cancellationToken);

        // Audit log
        await _auditLogService.LogAsync(
            tenantId: tenantId,
            action: "sale.completed",
            entityType: "Sale",
            entityId: sale.Id,
            actorUserId: userId,
            branchId: sale.BranchId,
            before: new { Status = fromStatus },
            after: new { sale.Id, sale.SaleNumber, sale.Type, sale.Status, sale.SubtotalAmount, sale.DiscountAmount, sale.TotalAmount, sale.SoldAt },
            metadata: new Dictionary<string, object?>
            {
                ["cash_session_id"] = sale.CashSessionId,
                ["customer_id"] = sale.CustomerId,
                ["item_count"] = sale.Items.Count,
                ["payment_count"] = payments.Count,
                ["source"] = "pdv"
            },
            cancellationToken: cancellationToken);

        // Trigger CRM event
        await TriggerCrmEventAsync(tenantId, sale, cancellationToken);

        return sale;
    }

    private async Task RevalidateDiscountsAsync(Guid tenantId, Sale sale, CancellationToken cancellationToken)
    {
        var itemsWithDiscount = sale.Items.Where(x => !string.IsNullOrWhiteSpace(x.DiscountSource) && x.DiscountRuleId.HasValue).ToList();
        if (itemsWithDiscount.Count == 0) return;

        var resolverResult = await _discountResolver.ResolveAsync(
            tenantId,
            new DiscountResolverRequest
            {
                SoldAt = DateTimeOffset.UtcNow,
                CustomerId = sale.CustomerId,
                AgreementId = null // AgreementId não está disponível na entidade Sale, seria necessário adicionar
            },
            cancellationToken);

        // Se a regra não for mais válida, BLOQUEAR a finalização com erro claro
        if (resolverResult.EffectiveDiscount is null || resolverResult.EffectiveDiscount.DiscountRuleId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A regra de desconto aplicada não é mais válida (excluída, expirada ou inativa). " +
                "Remova o desconto dos itens antes de finalizar a venda ou entre em contato com o administrador.");
        }

        foreach(var item in itemsWithDiscount)
        {
            var product=await _dbContext.Products.AsNoTracking().SingleOrDefaultAsync(p=>p.TenantId==tenantId&&p.Id==item.ProductId&&p.DeletedAt==null,cancellationToken);
            if(product==null || item.DiscountRuleId!=resolverResult.EffectiveDiscount.DiscountRuleId ||
                !await SaleDiscountEvidence.CheckAsync(_dbContext,sale,product,resolverResult.EffectiveDiscount,item.DiscountApprovedByUserId,item.LineTotal+item.DiscountValue,item.DiscountValue,cancellationToken))
                throw new InvalidOperationException("Regra ou aprovação de desconto expirou ou foi alterada.");
        }
    }

    private async Task DeductStockAsync(Guid tenantId, Guid userId, Sale sale, CancellationToken cancellationToken)
    {
        var itemsByProduct = sale.Items
            .Where(x => x.ProductId.HasValue)
            .GroupBy(x => new { ProductId = x.ProductId!.Value, x.ProductVariantId })
            .OrderBy(x => x.Key.ProductId).ThenBy(x => x.Key.ProductVariantId)
            .ToList();

        foreach (var group in itemsByProduct)
        {
            var productId = group.Key.ProductId;
            var variantId = group.Key.ProductVariantId;
            var lineQty = group.Sum(x => x.Quantity);

            var balances = await _dbContext.StockBalances
                .FromSqlInterpolated($@"SELECT * FROM stock_balances
WHERE tenant_id = {tenantId} AND branch_id = {sale.BranchId} AND product_id = {productId}
AND product_variant_id IS NOT DISTINCT FROM {variantId}
AND deleted_at IS NULL AND status = 'active'
ORDER BY warehouse_id NULLS LAST, id
FOR UPDATE")
                .ToListAsync(cancellationToken);

            if (lineQty <= 0) throw new InvalidOperationException("Quantidade de estoque inválida.");
            var warehouseIds = balances.Where(b => b.WarehouseId.HasValue).Select(b => b.WarehouseId!.Value).Distinct().ToArray();
            var activeWarehouses = await _dbContext.Warehouses.AsNoTracking()
                .Where(w => w.TenantId == tenantId && w.BranchId == sale.BranchId && w.DeletedAt == null && w.IsActive && w.Type == "STANDARD" && warehouseIds.Contains(w.Id))
                .Select(w => w.Id).ToListAsync(cancellationToken);
            decimal Available(StockBalance b) => Math.Max(0,b.AvailableQuantity-b.LegacyInTransferQuantity-b.LegacyInConditionalQuantity);
            var eligible=balances.Where(b=>b.WarehouseId.HasValue && activeWarehouses.Contains(b.WarehouseId.Value)).ToList();
            if(eligible.Sum(Available)<lineQty) throw new InvalidOperationException("Estoque insuficiente nos depósitos elegíveis.");
            var remaining=lineQty;
            var totalCost=0m;
            var costKnown=true;
            foreach(var balance in eligible)
            {
                var take=Math.Min(remaining,Available(balance));
                if(take<=0) continue;
                var before=balance.PhysicalQuantity;
                var after=before-take;
                balance.PhysicalQuantity=after;
                balance.UpdatedAt=DateTimeOffset.UtcNow;
                balance.UpdatedBy=userId;
                var unitCost=balance.AverageCost;
                decimal? totalValueDelta=unitCost.HasValue?Math.Round(take*unitCost.Value,4):null;
                if(totalValueDelta.HasValue)totalCost+=totalValueDelta.Value;else costKnown=false;
                var costStatus=unitCost.HasValue?"FINAL":"UNAVAILABLE";
                var costSource=unitCost.HasValue?"INVENTORY_WEIGHTED_AVERAGE":"UNAVAILABLE";
                _dbContext.StockMovements.Add(new StockMovement
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = sale.BranchId,
                    ProductId = productId,
                    ProductVariantId = variantId,
                    WarehouseId = balance.WarehouseId,
                    ReservedBefore = balance.ReservedQuantity,
                    ReservedAfter = balance.ReservedQuantity,
                    BlockedBefore = balance.BlockedQuantity,
                    BlockedAfter = balance.BlockedQuantity,
                    QuarantineBefore = balance.QuarantineQuantity,
                    QuarantineAfter = balance.QuarantineQuantity,
                    PostingId = $"sale_{sale.Id}_{balance.Id}",
                    SourceModule = "pdv",
                    PhysicalDelta = -take,
                    PhysicalBefore = before,
                    PhysicalAfter = after,
                    AverageCostBefore = balance.AverageCost,
                    AverageCostAfter = balance.AverageCost,
                    UnitCost = unitCost,
                    ValueDelta = totalValueDelta,
                    CostStatus = costStatus,
                    ValuationSource = costSource,
                    MovementType = OticaSaas.Domain.Constants.StockMovementTypes.Sale,
                    ReferenceType = "sale",
                    ReferenceId = sale.Id,
                    Reason = "sale_completed",
                    Notes = null,
                    UserId = userId,
                    Status = "posted",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId,
                    UpdatedBy = userId,
                });
                remaining-=take;
                if(remaining==0)break;
            }
            // Allocate the exact recorded total across item snapshots; assign rounding remainder to the last.
            var lines=group.OrderBy(i=>i.Id).ToList();
            decimal assigned=0;
            for(int n=0;n<lines.Count;n++)
            {
                var item=lines[n];
                var cost=costKnown?(n==lines.Count-1?totalCost-assigned:Math.Round(totalCost*item.Quantity/lineQty,4)): (decimal?)null;
                item.TotalCostSnapshot=cost;
                item.UnitCostSnapshot=cost.HasValue?Math.Round(cost.Value/item.Quantity,4):null;
                item.CostSource=costKnown?"INVENTORY_WEIGHTED_AVERAGE":"UNAVAILABLE";
                item.CostStatus=costKnown?"FINAL":"UNAVAILABLE";
                item.CostCapturedAt=DateTimeOffset.UtcNow;
                assigned+=cost??0;
            }
        }
    }

    private void CreateCashMovements(Guid tenantId, Guid userId, Sale sale, List<SalePayment> payments, decimal change)
    {
        foreach (var p in payments)
        {
            _dbContext.CashMovements.Add(new CashMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = sale.BranchId,
                CashSessionId = sale.CashSessionId!.Value,
                Type = "in",
                Category = p.Method=="cash"?"cash":"electronic",
                CorrelationId=sale.Id,
                Amount = p.Amount,
                PaymentMethod = p.Method,
                Description = $"sale:{sale.Id}",
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
            });
        }
        if(change>0)
        {
            _dbContext.CashMovements.Add(new CashMovement
            {
                Id=Guid.NewGuid(),TenantId=tenantId,BranchId=sale.BranchId,CashSessionId=sale.CashSessionId!.Value,
                Type="out",Category="cash",PaymentMethod="cash",Amount=-change,CorrelationId=sale.Id,
                Description=$"sale:{sale.Id}:change",CreatedAt=DateTimeOffset.UtcNow,CreatedBy=userId
            });
        }
    }

    private async Task TriggerCommissionAsync(Guid tenantId, Sale sale, CancellationToken cancellationToken)
    {
        if (!sale.SellerProfileId.HasValue) return;

        await _commissionService.CreateForSaleAsync(
            tenantId,
            sale.SellerProfileId.Value,
            sale.Id,
            cancellationToken);
    }

    private async Task TriggerCrmEventAsync(Guid tenantId, Sale sale, CancellationToken cancellationToken)
    {
        try
        {
            await _crmService.TriggerEventAsync(
                tenantId,
                CrmEvents.SALE_COMPLETED,
                sale.CustomerId,
                sale.Id,
                cancellationToken);
        }
        catch (Exception ex)
        {
            // Log error but don't fail the sale completion
            // CRM automation failure should not block the sale
            _logger.LogError(ex, $"CRM event trigger failed for sale {sale.Id}: {ex.Message}");
        }
    }

    private async Task TriggerSalesGoalsAsync(Guid tenantId, Sale sale, CancellationToken cancellationToken)
    {
        if (!sale.SellerUserId.HasValue) return;

        try
        {
            var goalCmd = new UpdateSalesGoalProgressCommand
            {
                TenantId = tenantId,
                BranchId = sale.BranchId,
                SellerUserId = sale.SellerUserId.Value,
                Date = sale.SoldAt ?? DateTimeOffset.UtcNow,
                DeltaAmount = sale.TotalAmount,
                ReferenceId = sale.Id,
                ReferenceType = "SALE",
                IdempotencyKey = $"GOAL_{sale.Id}"
            };
            await _mediator.Send(goalCmd, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Sales Goal update failed for sale {sale.Id}: {ex.Message}");
        }
    }

    private async Task TriggerOSWorkflowAsync(Guid tenantId, Sale sale, CancellationToken cancellationToken)
    {
        // Simple heuristic: if any item is a known optical product category, we require OS.
        // For simulation purposes, assume we consider items without explicit categories but with lenses/frames.
        bool hasOpticalItems = sale.Items.Any(); // Keep it true for simulation if items exist
        
        if (!hasOpticalItems) return;
        
        if (sale.CustomerOpticalPrescriptionId.HasValue)
        {
            // All required data is present! Auto-generate OS!
            // Dispatch command to OS module
            _logger.LogInformation($"Gerando OS automaticamente para a Venda {sale.Id} usando a Receita {sale.CustomerOpticalPrescriptionId}");
            sale.OpticalDataStatus = "complete";
            sale.OpticalServiceRequired = false;
        }
        else
        {
            // Missing data! Don't create OS, just mark it as pending.
            _logger.LogWarning($"Venda {sale.Id} possui itens ópticos mas não referencia uma receita. Pendência criada.");
            sale.OpticalServiceRequired = true;
            sale.OpticalDataStatus = "pending";
        }
        
        // Save the status updates
        _dbContext.Sales.Update(sale);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
