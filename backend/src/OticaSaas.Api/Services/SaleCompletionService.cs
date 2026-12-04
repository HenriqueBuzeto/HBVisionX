using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Contracts.Sales;
using OticaSaas.Api.Enums;
using OticaSaas.Api.Extensions;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Application.Modules.Sales.Services;
using OticaSaas.Domain;
using OticaSaas.Domain.Entities;
using OticaSaas.Domain.Entities.Enums.OS;
using OticaSaas.Domain.Services.OS;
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
    private readonly IOpticalServiceOrderNumberGenerator _osNumberGenerator;
    private readonly ILogger<SaleCompletionService> _logger;

    public SaleCompletionService(
        AppDbContext dbContext,
        DiscountResolverService discountResolver,
        AuditLogService auditLogService,
        CommissionService commissionService,
        CrmService crmService,
        ISender mediator,
        IOpticalServiceOrderNumberGenerator osNumberGenerator,
        ILogger<SaleCompletionService> logger)
    {
        _dbContext = dbContext;
        _discountResolver = discountResolver;
        _auditLogService = auditLogService;
        _commissionService = commissionService;
        _crmService = crmService;
        _mediator = mediator;
        _osNumberGenerator = osNumberGenerator;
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
            if (existing.SaleId != saleId)
            {
                throw new InvalidOperationException($"A chave de idempotência '{key}' já foi utilizada para outra venda ({existing.SaleId}) neste tenant.");
            }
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

        await MarkOpticalRequirementAsync(tenantId, sale, cancellationToken);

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

        // Financial receivables (para parcelamentos/crediário/boleto e vendas com contas a receber)
        await CreateFinancialReceivablesAsync(tenantId, userId, sale, payments, cancellationToken);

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

        // Persistência Atômica / Transacional da Ordem de Serviço Óptica (HBVX-OPS-009)
        await GenerateOpticalServiceOrderInsideTransactionAsync(tenantId, userId, sale, cancellationToken);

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
                if (winner.SaleId != sale.Id)
                {
                    await tx.RollbackAsync(cancellationToken);
                    throw new InvalidOperationException($"A chave de idempotência '{key}' já foi consumida por outra venda ({winner.SaleId}).");
                }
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

        // Recompor exposição de crédito do cliente pós-commit se a venda gerou parcelas a prazo
        if (sale.CustomerId.HasValue)
        {
            try
            {
                var creditEngine = new OticaSaas.Application.Services.Credit.CustomerCreditEngineService(
                    _dbContext,
                    Microsoft.Extensions.Logging.Abstractions.NullLogger<OticaSaas.Application.Services.Credit.CustomerCreditEngineService>.Instance);
                await creditEngine.RebuildExposureAsync(tenantId, sale.CustomerId.Value, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falha ao recalcular exposição de crédito do cliente {CustomerId} após venda {SaleId}", sale.CustomerId, sale.Id);
            }
        }

        // Disparar integrações (Side-effects pós-commit unificados)
        await TriggerCommissionAsync(tenantId, sale, cancellationToken);
        await TriggerSalesGoalsAsync(tenantId, sale, cancellationToken);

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
            var methodNormalized = p.Method.Trim().ToLowerInvariant();
            // Carnê próprio e boleto faturado a prazo NÃO geram entrada imediata no caixa físico
            var isDeferred = methodNormalized.Contains("boleto") || methodNormalized.Contains("carne") || methodNormalized.Contains("carnê") || methodNormalized.Contains("crediario");
            if (isDeferred) continue;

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

    private async Task CreateFinancialReceivablesAsync(Guid tenantId, Guid userId, Sale sale, List<SalePayment> payments, CancellationToken cancellationToken)
    {
        var paymentIndex = 1;
        var currentYear = DateTime.UtcNow.Year;

        foreach (var payment in payments)
        {
            var methodNormalized = payment.Method.Trim().ToLowerInvariant();
            
            // Paid para Cartão/Pix/Dinheiro à vista; Open para Boleto/Carnê/Crediário próprio
            var isDeferredPayment = methodNormalized.Contains("boleto") || methodNormalized.Contains("carne") || methodNormalized.Contains("carnê") || methodNormalized.Contains("crediario");
            var status = isDeferredPayment ? "OPEN" : "PAID";
            var paidAmount = isDeferredPayment ? 0m : payment.Amount;

            var recNumber = $"REC-{sale.BranchId.ToString().Substring(0, 4).ToUpper()}-{currentYear}-{sale.SaleNumber ?? sale.Id.ToString().Substring(0, 8).ToUpper()}-{paymentIndex}";

            var receivable = new FinancialReceivable
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = sale.BranchId,
                SaleId = sale.Id,
                SalePaymentId = payment.Id,
                CustomerId = sale.CustomerId,
                ReceivableNumber = recNumber,
                Description = $"Recebível da Venda {sale.SaleNumber} (Parcela {paymentIndex}/{payments.Count})",
                InstallmentNumber = paymentIndex,
                TotalInstallments = payments.Count,
                Amount = payment.Amount,
                OriginalAmount = payment.Amount,
                PaidAmount = paidAmount,
                Status = status,
                Source = "sale",
                PaymentMethod = payment.Method,
                IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
                DueDate = isDeferredPayment ? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30 * paymentIndex)) : DateOnly.FromDateTime(DateTime.UtcNow),
                PaidDate = isDeferredPayment ? null : DateOnly.FromDateTime(DateTime.UtcNow),
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                UpdatedAt = DateTimeOffset.UtcNow,
                UpdatedBy = userId
            };

            _dbContext.FinancialReceivables.Add(receivable);
            paymentIndex++;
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
            var competency = (sale.SoldAt ?? DateTimeOffset.UtcNow).ToString("yyyy-MM");
            var goalCmd = new UpdateSalesGoalProgressCommand
            {
                TenantId = tenantId,
                BranchId = sale.BranchId,
                SellerId = sale.SellerUserId,
                SellerUserId = sale.SellerUserId.Value,
                CompetencyPeriod = competency,
                Date = sale.SoldAt ?? DateTimeOffset.UtcNow,
                DeltaAmount = sale.TotalAmount,
                SourceSaleId = sale.Id,
                ReferenceId = sale.Id,
                ReferenceType = "SALE",
                Reason = $"Acréscimo automático por Venda {sale.SaleNumber ?? sale.Id.ToString()}",
                IdempotencyKey = $"GOAL_{sale.Id}"
            };
            await _mediator.Send(goalCmd, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Sales Goal update failed for sale {sale.Id}: {ex.Message}");
        }
    }

    private async Task GenerateOpticalServiceOrderInsideTransactionAsync(Guid tenantId, Guid userId, Sale sale, CancellationToken cancellationToken)
    {
        // 1. Verificar se a venda já possui OS vinculada (idempotência defensiva sob concorrência)
        var existingOs = await _dbContext.OpticalServiceOrders
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.SaleId == sale.Id, cancellationToken);

        if (existingOs != null)
        {
            sale.OpticalServiceRequired = true;
            sale.OpticalDataStatus = "complete";
            return;
        }

        // 2. Identificar produtos reais da venda e classificar se há itens ópticos (armação/lentes)
        var productIds = sale.Items
            .Where(x => x.ProductId.HasValue)
            .Select(x => x.ProductId!.Value)
            .Distinct()
            .ToList();

        var products = await _dbContext.Products
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var opticalTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "frame",
            "lens",
            "contact_lens",
            "assembled_glasses"
        };

        var opticalItems = sale.Items
            .Where(x => x.ProductId.HasValue && products.TryGetValue(x.ProductId.Value, out var prod) && opticalTypes.Contains(prod.ProductType))
            .ToList();

        bool hasOpticalItems = opticalItems.Any();

        if (!hasOpticalItems)
        {
            // Venda comercial sem itens de laboratório óptico (acessórios, estojos, produtos avulsos)
            sale.OpticalServiceRequired = false;
            sale.OpticalDataStatus = "not_required";
            return;
        }

        sale.OpticalServiceRequired = true;

        // 3. Se não houver cliente ou se não houver receita associada, explicitar pendência operacional sem criar OS fictícia
        if (!sale.CustomerId.HasValue || !sale.CustomerOpticalPrescriptionId.HasValue)
        {
            _logger.LogWarning($"Venda {sale.Id} possui itens ópticos mas não possui receita associada (CustomerOpticalPrescriptionId is null). Pendência registrada.");
            sale.OpticalDataStatus = "pending_prescription";
            return;
        }

        // 4. Carregar prescrição óptica real do cliente sob o mesmo tenant
        var prescription = await _dbContext.CustomerOpticalPrescriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == sale.CustomerOpticalPrescriptionId.Value && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (prescription == null)
        {
            _logger.LogWarning($"Receita {sale.CustomerOpticalPrescriptionId} não encontrada para o Tenant {tenantId}. Pendência registrada para a venda {sale.Id}.");
            sale.OpticalDataStatus = "pending_prescription";
            return;
        }

        // 5. Resolver SellerProfileId (obrigatório pelo schema de OpticalServiceOrder)
        Guid sellerProfileId = Guid.Empty;
        if (sale.SellerProfileId.HasValue && sale.SellerProfileId.Value != Guid.Empty)
        {
            sellerProfileId = sale.SellerProfileId.Value;
        }
        else if (sale.SellerUserId.HasValue)
        {
            var profile = await _dbContext.SellerProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(sp => sp.TenantId == tenantId && sp.UserId == sale.SellerUserId.Value, cancellationToken);
            if (profile != null)
            {
                sellerProfileId = profile.Id;
            }
        }

        if (sellerProfileId == Guid.Empty)
        {
            var anyProfile = await _dbContext.SellerProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(sp => sp.TenantId == tenantId, cancellationToken);
            if (anyProfile != null)
            {
                sellerProfileId = anyProfile.Id;
            }
            else
            {
                // Criar SellerProfile padrão caso a base não possua nenhum configurado
                var newProfile = new SellerProfile
                {
                    TenantId = tenantId,
                    UserId = userId,
                    CommissionPercent = 0m,
                    MonthlyGoalAmount = 0m,
                    Role = "Vendedor",
                    Status = "active",
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                _dbContext.SellerProfiles.Add(newProfile);
                await _dbContext.SaveChangesAsync(cancellationToken);
                sellerProfileId = newProfile.Id;
            }
        }

        // 6. Gerar número de OS sequencial oficial atômico
        var currentYear = DateTime.UtcNow.Year;
        var osNumber = await _osNumberGenerator.GenerateNextNumberAsync(tenantId, sale.BranchId, currentYear, cancellationToken);

        // 7. Montar Snapshot de Prescrição com esferas/cilindros normalizados em múltiplos de 0.25
        var rxRight = prescription.RightEye != null
            ? new OpticalEyePrescription(
                prescription.RightEye.Sphere,
                prescription.RightEye.Cylinder,
                prescription.RightEye.Axis,
                prescription.RightEye.Addition,
                prescription.RightEye.PrismHorizontal,
                prescription.RightEye.PrismHorizontalBase,
                prescription.RightEye.PrismVertical,
                prescription.RightEye.PrismVerticalBase)
            : new OpticalEyePrescription(0m, 0m, null, 0m);

        var rxLeft = prescription.LeftEye != null
            ? new OpticalEyePrescription(
                prescription.LeftEye.Sphere,
                prescription.LeftEye.Cylinder,
                prescription.LeftEye.Axis,
                prescription.LeftEye.Addition,
                prescription.LeftEye.PrismHorizontal,
                prescription.LeftEye.PrismHorizontalBase,
                prescription.LeftEye.PrismVertical,
                prescription.LeftEye.PrismVerticalBase)
            : new OpticalEyePrescription(0m, 0m, null, 0m);

        var rxSnapshot = new OpticalPrescriptionSnapshot(
            prescription.PrescriptionDate,
            prescription.ExpiryDate,
            prescription.PrescriberName,
            prescription.PrescriberRegistration,
            prescription.Notes,
            prescription.Id,
            rxRight,
            rxLeft
        );

        var measurements = new ServiceOrderMeasurements(null, null, null, null, null, null);

        // 8. Identificar Armação da venda para snapshot do Frame
        var frameItem = opticalItems.FirstOrDefault(x => x.ProductId.HasValue && products.TryGetValue(x.ProductId.Value, out var p) && p.ProductType.Equals("frame", StringComparison.OrdinalIgnoreCase));
        ServiceOrderFrame frameVo;
        if (frameItem != null && frameItem.ProductId.HasValue)
        {
            var frameEntity = await _dbContext.Frames
                .AsNoTracking()
                .Include(f => f.ShapeEntity)
                .Include(f => f.PrimaryColor)
                .FirstOrDefaultAsync(f => f.ProductId == frameItem.ProductId.Value && f.TenantId == tenantId, cancellationToken);

            frameVo = new ServiceOrderFrame(
                FrameSource.CATALOG,
                frameItem.ProductId.Value,
                frameItem.ProductVariantId,
                frameItem.BrandNameSnapshot ?? products[frameItem.ProductId.Value].Name,
                frameItem.ModelCodeSnapshot ?? frameEntity?.Model ?? "Modelo Catálogo",
                frameEntity?.InternalCode,
                products[frameItem.ProductId.Value].Sku,
                frameItem.ColorNameSnapshot ?? frameEntity?.Color,
                frameEntity?.Material,
                frameItem.ShapeNameSnapshot ?? frameEntity?.Shape,
                frameEntity?.EyeSize,
                frameEntity?.MeasureB,
                frameEntity?.Bridge,
                frameEntity?.Ed,
                frameEntity?.Temple
            );
        }
        else
        {
            frameVo = new ServiceOrderFrame(
                FrameSource.CUSTOMER_OWNED,
                null,
                null,
                "Armação Própria do Cliente",
                "Própria",
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null
            );
        }

        var labTracking = new ServiceOrderLabTracking(null, null, null, null, null);

        // 9. Instanciar e vincular OpticalServiceOrder
        var expectedDeliveryAt = DateTimeOffset.UtcNow.AddDays(7);
        var os = new OpticalServiceOrder(
            tenantId,
            sale.BranchId,
            osNumber,
            sale.CustomerId.Value,
            sellerProfileId,
            expectedDeliveryAt,
            rxSnapshot,
            measurements,
            frameVo,
            labTracking,
            quoteId: null,
            saleId: sale.Id
        );

        // Snapshot comercial fiel à venda realizada
        os.UpdateCommercialSnapshot(
            grossAmount: sale.SubtotalAmount,
            discountAmount: sale.DiscountAmount,
            netAmount: sale.TotalAmount
        );
        os.FreezeCommercial(DateTimeOffset.UtcNow);

        // 10. Mapear ServiceOrderItems
        foreach (var item in sale.Items)
        {
            ServiceOrderItemType itemType = ServiceOrderItemType.SERVICE;
            if (item.ProductId.HasValue && products.TryGetValue(item.ProductId.Value, out var pr))
            {
                if (pr.ProductType.Equals("frame", StringComparison.OrdinalIgnoreCase)) itemType = ServiceOrderItemType.FRAME;
                else if (pr.ProductType.Equals("lens", StringComparison.OrdinalIgnoreCase)) itemType = ServiceOrderItemType.LENS_RIGHT;
                else itemType = ServiceOrderItemType.ADDON;
            }

            var soItem = new ServiceOrderItem(
                tenantId: tenantId,
                opticalServiceOrderId: os.Id,
                itemType: itemType,
                descriptionSnapshot: string.IsNullOrWhiteSpace(item.Description) ? "Item Óptico" : item.Description,
                quantity: item.Quantity > 0 ? item.Quantity : 1m,
                grossUnitPrice: item.UnitPrice,
                itemDiscountAmount: item.DiscountValue,
                allocatedOrderDiscountAmount: 0m,
                productId: item.ProductId,
                variantId: item.ProductVariantId,
                skuSnapshot: item.ProductId.HasValue && products.TryGetValue(item.ProductId.Value, out var prodSku) ? prodSku.Sku : null,
                brandSnapshot: item.BrandNameSnapshot,
                requiresStockReservation: false, // Estoque físico já foi deduzido diretamente na conclusão da venda
                stockReservationId: null
            );

            os.Items.Add(soItem);
        }

        // 11. Registrar log de evento de criação canônica
        os.AddEventLog(
            ServiceOrderStatus.DRAFT,
            ServiceOrderStatus.DRAFT,
            userId,
            "OS gerada automaticamente na finalização da Venda óptica.",
            System.Text.Json.JsonSerializer.Serialize(new { SaleId = sale.Id, SaleNumber = sale.SaleNumber, SaleTotal = sale.TotalAmount })
        );

        _dbContext.OpticalServiceOrders.Add(os);

        // Venda recebe status 100% completo e rastreável
        sale.OpticalDataStatus = "complete";
        sale.OpticalServiceRequired = true;

        _logger.LogInformation($"Ordem de Serviço #{os.OrderNumber} (Id: {os.Id}) criada e persistida com sucesso na mesma transação da Venda {sale.Id}.");
    }

    public async Task<OpticalServiceOrder> AttachPrescriptionAndGenerateOSAsync(
        Guid tenantId,
        Guid userId,
        Guid saleId,
        Guid prescriptionId,
        CancellationToken cancellationToken)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Bloqueio pessimista da venda
        var lockedSales = await _dbContext.Sales
            .FromSqlInterpolated($@"SELECT * FROM sales
WHERE tenant_id = {tenantId} AND id = {saleId} AND deleted_at IS NULL
FOR UPDATE")
            .ToListAsync(cancellationToken);

        var sale = lockedSales.FirstOrDefault();
        if (sale is null)
        {
            throw new InvalidOperationException("Venda não encontrada.");
        }

        if (!string.Equals(sale.Status, "completed", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Apenas vendas concluídas podem receber vinculação posterior de receita.");
        }

        // Se já existe OS vinculada, retornar idempotentemente
        var existingOs = await _dbContext.OpticalServiceOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.SaleId == sale.Id, cancellationToken);

        if (existingOs != null)
        {
            sale.OpticalDataStatus = "complete";
            await _dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return existingOs;
        }

        // Validar receita existente pertencente ao mesmo cliente e tenant
        var prescription = await _dbContext.CustomerOpticalPrescriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == prescriptionId && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (prescription == null)
        {
            throw new InvalidOperationException("Receita óptica não encontrada.");
        }

        if (sale.CustomerId.HasValue && prescription.CustomerId != sale.CustomerId.Value)
        {
            throw new InvalidOperationException("A receita informada pertence a um cliente diferente do cliente da venda.");
        }

        // Associar receita à venda
        sale.CustomerOpticalPrescriptionId = prescription.Id;
        if (!sale.CustomerId.HasValue)
        {
            sale.CustomerId = prescription.CustomerId;
        }

        // Carregar itens da venda
        await _dbContext.Entry(sale).Collection(x => x.Items).LoadAsync(cancellationToken);

        // Gerar OS atomicamente
        await GenerateOpticalServiceOrderInsideTransactionAsync(tenantId, userId, sale, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        var createdOs = await _dbContext.OpticalServiceOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.SaleId == sale.Id, cancellationToken);

        if (createdOs == null)
        {
            throw new InvalidOperationException("Falha ao persistir a Ordem de Serviço na recuperação da venda.");
        }

        // Log de auditoria da recuperação
        await _auditLogService.LogAsync(
            tenantId: tenantId,
            action: "sale.prescription_attached_os_generated",
            entityType: "OpticalServiceOrder",
            entityId: createdOs.Id,
            actorUserId: userId,
            branchId: sale.BranchId,
            after: new { SaleId = sale.Id, PrescriptionId = prescription.Id, OSId = createdOs.Id, OSNumber = createdOs.OrderNumber },
            cancellationToken: cancellationToken);

        return createdOs;
    }

    private async Task MarkOpticalRequirementAsync(Guid tenantId, Sale sale, CancellationToken cancellationToken)
    {
        var productIds = sale.Items.Where(i => i.ProductId.HasValue)
            .Select(i => i.ProductId!.Value).Distinct().ToArray();
        var hasOpticalItems = await _dbContext.Products.AsNoTracking().AnyAsync(
            p => p.TenantId == tenantId && productIds.Contains(p.Id)
                && (p.ProductType == "frame" || p.ProductType == "lens"), cancellationToken);
        if (!hasOpticalItems) return;

        // A prescription reference is not evidence that an OS was created.
        // Keep the requirement pending until the actual OS workflow handles it.
        sale.OpticalServiceRequired = true;
        sale.OpticalDataStatus = "pending";
    }
}
