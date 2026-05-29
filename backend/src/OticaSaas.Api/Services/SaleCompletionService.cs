using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Api.Contracts.Sales;
using OticaSaas.Api.Enums;
using OticaSaas.Api.Extensions;
using OticaSaas.Api.Services;
using OticaSaas.Domain;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class SaleCompletionService
{
    private readonly AppDbContext _dbContext;
    private readonly DiscountResolverService _discountResolver;
    private readonly AuditLogService _auditLogService;
    private readonly CommissionService _commissionService;
    private readonly CrmService _crmService;
    private readonly ILogger<SaleCompletionService> _logger;

    public SaleCompletionService(
        AppDbContext dbContext,
        DiscountResolverService discountResolver,
        AuditLogService auditLogService,
        CommissionService commissionService,
        CrmService crmService,
        ILogger<SaleCompletionService> logger)
    {
        _dbContext = dbContext;
        _discountResolver = discountResolver;
        _auditLogService = auditLogService;
        _commissionService = commissionService;
        _crmService = crmService;
        _logger = logger;
    }

    public async Task<Sale> CompleteAsync(Guid tenantId, Guid userId, Guid saleId, CompleteSaleRequest request, CancellationToken cancellationToken)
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
        if (Math.Round(paid, 2) < Math.Round(sale.TotalAmount, 2))
            throw new InvalidOperationException("Pagamento incompleto para finalizar a venda.");

        var change = Math.Max(0m, paid - sale.TotalAmount);

        // Revalidate discounts
        await RevalidateDiscountsAsync(tenantId, sale, cancellationToken);

        // Deduct stock
        await DeductStockAsync(tenantId, userId, sale, cancellationToken);

        // Mark sale completed + assign number
        var fromStatus = sale.Status;
        sale.Status = SaleStatus.Completed.ToString();
        sale.SoldAt = DateTimeOffset.UtcNow;
        sale.UpdatedAt = DateTimeOffset.UtcNow;
        sale.UpdatedBy = userId;

        if (string.IsNullOrWhiteSpace(sale.SaleNumber))
        {
            var result = await _dbContext.Database
                .SqlQueryRaw<string>("SELECT public.fn_generate_sale_number();")
                .ToListAsync(cancellationToken);

            sale.SaleNumber = result.FirstOrDefault();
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
            ToStatus = SaleStatus.Completed.ToString(),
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

        // Trigger commission
        await TriggerCommissionAsync(tenantId, sale, cancellationToken);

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

        // Verificar se a regra ainda é a mesma
        foreach (var item in itemsWithDiscount)
        {
            if (item.DiscountRuleId != resolverResult.EffectiveDiscount.DiscountRuleId)
            {
                throw new InvalidOperationException(
                    $"A regra de desconto aplicada mudou. " +
                    $"Regra armazenada: {item.DiscountRuleId}, Regra atual: {resolverResult.EffectiveDiscount.DiscountRuleId}. " +
                    $"Remova o desconto do item antes de finalizar a venda.");
            }
        }
    }

    private async Task DeductStockAsync(Guid tenantId, Guid userId, Sale sale, CancellationToken cancellationToken)
    {
        var grouped = sale.Items
            .Where(x => x.ProductId.HasValue)
            .GroupBy(x => x.ProductId!.Value)
            .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToList();

        foreach (var line in grouped)
        {
            var balances = await _dbContext.StockBalances
                .FromSqlInterpolated($@"SELECT * FROM stock_balances
WHERE tenant_id = {tenantId} AND branch_id = {sale.BranchId} AND product_id = {line.ProductId}
FOR UPDATE")
                .ToListAsync(cancellationToken);

            var balance = balances.FirstOrDefault();
            if (balance is null)
                throw new InvalidOperationException("Saldo de estoque não encontrado para um item da venda.");

            var available = balance.PhysicalQty
                - balance.ReservedQty
                - balance.InTransferQty
                - balance.InConditionalQty
                - balance.BlockedQty;

            if (available < line.Qty)
                throw new InvalidOperationException("Estoque insuficiente para finalizar a venda.");

            var before = balance.PhysicalQty;
            var after = before - line.Qty;

            balance.PhysicalQty = after;
            balance.UpdatedAt = DateTimeOffset.UtcNow;
            balance.UpdatedBy = userId;

            _dbContext.StockMovements.Add(new StockMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = sale.BranchId,
                ProductId = line.ProductId,
                QuantityDelta = -line.Qty,
                QuantityBefore = before,
                QuantityAfter = after,
                MovementType = "sale",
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
                Amount = p.Amount,
                PaymentMethod = p.Method,
                Description = change > 0m
                    ? $"sale:{sale.Id} (troco {change:0.00})"
                    : $"sale:{sale.Id}",
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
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
}
