using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Contracts.Sales;
using OticaSaas.Api.Enums;
using OticaSaas.Api.Extensions;
using OticaSaas.Application.Common.Interfaces;
using OticaSaas.Domain;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class SaleFinalizationService
{
    private readonly AppDbContext _dbContext;
    private readonly DiscountResolverService _discountResolver;
    private readonly AuditLogService _auditLogService;
    private readonly CommissionService _commissionService;
    private readonly CrmService _crmService;
    private readonly FiscalDocumentService _fiscalService;
    private readonly IFinancialReceivableNumberGenerator _receivableNumberGenerator;
    private readonly ILogger<SaleFinalizationService> _logger;

    public SaleFinalizationService(
        AppDbContext dbContext,
        DiscountResolverService discountResolver,
        AuditLogService auditLogService,
        CommissionService commissionService,
        CrmService crmService,
        FiscalDocumentService fiscalService,
        IFinancialReceivableNumberGenerator receivableNumberGenerator,
        ILogger<SaleFinalizationService> logger)
    {
        _dbContext = dbContext;
        _discountResolver = discountResolver;
        _auditLogService = auditLogService;
        _commissionService = commissionService;
        _crmService = crmService;
        _fiscalService = fiscalService;
        _receivableNumberGenerator = receivableNumberGenerator;
        _logger = logger;
    }

    public async Task<Sale> CompleteAsync(Guid tenantId, Guid userId, Guid saleId, CompleteSaleRequest request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("CompleteAsync (Simulated PDV) - TenantId: {TenantId}, UserId: {UserId}, SaleId: {SaleId}", tenantId, userId, saleId);
        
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
            var already = await _dbContext.Sales
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == existing.SaleId && x.DeletedAt == null, cancellationToken);

            if (already is not null) return already;
        }

        List<Sale> lockedSales;
        if (_dbContext.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
        {
            lockedSales = await _dbContext.Sales
                .Where(x => x.TenantId == tenantId && x.Id == saleId && x.DeletedAt == null)
                .ToListAsync(cancellationToken);
        }
        else
        {
            lockedSales = await _dbContext.Sales
                .FromSqlInterpolated($@"SELECT * FROM sales WHERE tenant_id = {tenantId} AND id = {saleId} AND deleted_at IS NULL FOR UPDATE")
                .ToListAsync(cancellationToken);
        }

        var sale = lockedSales.FirstOrDefault();
        if (sale is null) throw new InvalidOperationException("Venda não encontrada.");

        await _dbContext.Entry(sale).Collection(x => x.Items).LoadAsync(cancellationToken);

        if (string.Equals(sale.Status, "completed", StringComparison.OrdinalIgnoreCase))
        {
            return sale;
        }

        if (!string.Equals(sale.Status, "draft", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(sale.Status, "pending_payment", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(sale.Status, "paid", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Somente vendas em draft, pending_payment ou paid podem ser finalizadas.");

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
        if (Math.Round(paid, 2) < Math.Round(sale.TotalAmount, 2))
        {
            throw new InvalidOperationException("Pagamento incompleto para finalizar a venda.");
        }

        var change = Math.Max(0m, paid - sale.TotalAmount);

        // Stock deduction
        await DeductStockAsync(tenantId, userId, sale, cancellationToken);

        var fromStatus = sale.Status;
        sale.Status = SaleStatus.Completed.ToString();
        sale.SoldAt = DateTimeOffset.UtcNow;
        sale.UpdatedAt = DateTimeOffset.UtcNow;
        sale.UpdatedBy = userId;

        if (string.IsNullOrWhiteSpace(sale.SaleNumber))
        {
            if (_dbContext.Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory")
            {
                sale.SaleNumber = "SIM-SALE-" + Guid.NewGuid().ToString("N")[..8];
            }
            else
            {
                var result = await _dbContext.Database
                    .SqlQueryRaw<string>("SELECT public.fn_generate_sale_number();")
                    .ToListAsync(cancellationToken);

                sale.SaleNumber = result.FirstOrDefault();
            }
        }

        // Create cash movements
        CreateCashMovements(tenantId, userId, sale, payments, change);

        // Create financial receivables
        await CreateFinancialReceivablesAsync(tenantId, userId, sale, payments, cancellationToken);

        // Add history and idempotency
        _dbContext.SaleStatusHistories.Add(new SaleStatusHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = sale.BranchId,
            SaleId = sale.Id,
            FromStatus = fromStatus,
            ToStatus = SaleStatus.Completed.ToString(),
            Reason = "completed",
            ChangedAt = DateTimeOffset.UtcNow,
            ChangedBy = userId,
        });

        _dbContext.SaleIdempotencies.Add(new SaleIdempotency
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = sale.Id,
            IdempotencyKey = key,
            CreatedAt = DateTimeOffset.UtcNow,
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        // Create & Transmit Simulated Fiscal Document
        if (_fiscalService is not null)
        {
            await _fiscalService.CreateAndTransmitSimulatedAsync(tenantId, userId, sale, key, cancellationToken);
        }

        await tx.CommitAsync(cancellationToken);

        // Commissions and CRM
        if (sale.SellerProfileId.HasValue)
        {
            await _commissionService.CreateForSaleAsync(tenantId, sale.SellerProfileId.Value, sale.Id, cancellationToken);
        }

        try
        {
            if (_crmService is not null)
            {
                await _crmService.TriggerEventAsync(tenantId, CrmEvents.SALE_COMPLETED, sale.CustomerId, sale.Id, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"CRM event trigger failed for sale {sale.Id}");
        }

        if (_auditLogService is not null)
        {
            await _auditLogService.LogAsync(
                tenantId: tenantId, action: "sale.completed", entityType: "Sale", entityId: sale.Id, actorUserId: userId, branchId: sale.BranchId,
                before: new { Status = fromStatus },
                after: new { sale.Id, sale.SaleNumber, sale.Status, sale.FiscalStatus, sale.TotalAmount },
                cancellationToken: cancellationToken);
        }

        return sale;
    }

    private async Task DeductStockAsync(Guid tenantId, Guid userId, Sale sale, CancellationToken cancellationToken)
    {
        foreach (var item in sale.Items)
        {
            if (!item.ProductId.HasValue) continue;

            var product = await _dbContext.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == item.ProductId.Value && x.DeletedAt == null, cancellationToken);

            if (product is null || !product.StockControl) continue;

            var balance = await _dbContext.StockBalances
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.BranchId == sale.BranchId && x.ProductId == item.ProductId.Value && x.DeletedAt == null, cancellationToken);

            if (balance is null)
            {
                balance = new StockBalance
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BranchId = sale.BranchId,
                    ProductId = item.ProductId.Value,
                    PhysicalQuantity = 0,
                    ReservedQuantity = 0,
                    BlockedQuantity = 0,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow,
                };
                _dbContext.StockBalances.Add(balance);
            }

            var before = balance.PhysicalQuantity;
            var after = before - item.Quantity;
            balance.PhysicalQuantity = after;
            balance.UpdatedAt = DateTimeOffset.UtcNow;

            decimal? unitCost = balance.AverageCost;
            decimal? totalValueDelta = unitCost.HasValue ? Math.Round(item.Quantity * unitCost.Value, 4) : null;
            string costStatus = unitCost.HasValue ? "FINAL" : "UNAVAILABLE";
            string costSource = unitCost.HasValue ? "INVENTORY_WEIGHTED_AVERAGE" : "UNAVAILABLE";

            if (unitCost.HasValue)
            {
                item.UnitCostSnapshot = unitCost.Value;
                item.TotalCostSnapshot = totalValueDelta;
                item.CostSource = "INVENTORY_WEIGHTED_AVERAGE";
                item.CostStatus = "FINAL";
                item.CostCapturedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                item.UnitCostSnapshot = null;
                item.TotalCostSnapshot = null;
                item.CostSource = "UNAVAILABLE";
                item.CostStatus = "UNAVAILABLE";
                item.CostCapturedAt = DateTimeOffset.UtcNow;
            }

            _dbContext.StockMovements.Add(new StockMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = sale.BranchId,
                ProductId = item.ProductId.Value,
                PhysicalDelta = -item.Quantity,
                PhysicalBefore = before,
                PhysicalAfter = after,
                AverageCostBefore = balance.AverageCost,
                AverageCostAfter = balance.AverageCost,
                UnitCost = unitCost,
                ValueDelta = totalValueDelta,
                CostStatus = costStatus,
                ValuationSource = costSource,
                MovementType = "sale",
                ReferenceType = "sale",
                ReferenceId = sale.Id,
                Reason = "sale",
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
            });
        }
    }

    private void CreateCashMovements(Guid tenantId, Guid userId, Sale sale, List<SalePayment> payments, decimal change)
    {
        var groupedPayments = payments.GroupBy(p => p.Method);

        foreach (var group in groupedPayments)
        {
            var method = group.Key;
            var totalAmount = group.Sum(p => p.Amount);

            var category = method.Trim().ToLowerInvariant() switch
            {
                "dinheiro" => "cash",
                _ => "electronic"
            };

            var cashMovementAmount = totalAmount;
            if (method.Trim().ToLowerInvariant() == "dinheiro" && change > 0)
            {
                cashMovementAmount -= change;
            }

            if (cashMovementAmount <= 0) continue;

            var cashSession = _dbContext.CashSessions.Local.FirstOrDefault(cs => cs.Id == sale.CashSessionId!.Value) 
                ?? _dbContext.CashSessions.FirstOrDefault(cs => cs.Id == sale.CashSessionId!.Value);

            if (cashSession is null) continue;

            var movement = new CashMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = sale.BranchId,
                CashSessionId = sale.CashSessionId!.Value,
                Type = "in",
                Category = category,
                Amount = cashMovementAmount,
                Description = $"Venda {sale.SaleNumber} - {method}",
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                CashSession = cashSession
            };

            _dbContext.CashMovements.Add(movement);
        }
    }

    private async Task CreateFinancialReceivablesAsync(Guid tenantId, Guid userId, Sale sale, List<SalePayment> payments, CancellationToken cancellationToken)
    {
        var paymentIndex = 1;
        var currentYear = DateTime.UtcNow.Year;

        foreach (var payment in payments)
        {
            var methodNormalized = payment.Method.Trim().ToLowerInvariant();
            
            // Paid for Card/Pix/Cash; Open for Boleto/Carnê
            var isDeferredPayment = methodNormalized.Contains("boleto") || methodNormalized.Contains("carne") || methodNormalized.Contains("carnê");
            var status = isDeferredPayment ? Domain.Constants.FinancialReceivableStatus.Open : Domain.Constants.FinancialReceivableStatus.Paid;
            var paidAmount = isDeferredPayment ? 0m : payment.Amount;

            var recNumber = await _receivableNumberGenerator.GenerateNumberAsync(tenantId, sale.BranchId, currentYear, cancellationToken);
            if (payments.Count > 1)
            {
                recNumber = $"{recNumber}/{paymentIndex}";
            }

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
                Source = Domain.Constants.FinancialReceivableSource.Sale,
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
}
