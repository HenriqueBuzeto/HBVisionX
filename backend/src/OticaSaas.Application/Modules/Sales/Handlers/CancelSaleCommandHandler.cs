using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.Commands;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Persistence.Repositories;
using OticaSaas.Application.Services.Inventory;

namespace OticaSaas.Application.Modules.Sales.Handlers;

public class CancelSaleCommandHandler : IRequestHandler<CancelSaleCommand, Result<Guid>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly SalesRepository _repository;
    private readonly AppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IStockMovementService _stockMovementService;
    private readonly MediatR.ISender _mediator;
    private readonly ILogger<CancelSaleCommandHandler> _logger;

    public CancelSaleCommandHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        SalesRepository repository,
        AppDbContext dbContext,
        IUnitOfWork unitOfWork,
        IStockMovementService stockMovementService,
        MediatR.ISender mediator,
        ILogger<CancelSaleCommandHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _stockMovementService = stockMovementService;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CancelSaleCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
            return Result<Guid>.Failure("Tenant não autenticado");

        if (!_currentUser.IsAuthenticated)
            return Result<Guid>.Failure("Usuário não autenticado");

        var tenantId = _currentTenant.TenantId!.Value;
        var userId = _currentUser.UserId!.Value;
        var request = command.Request;

        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var sale = await _repository.GetByIdForUpdateAsync(command.SaleId, tenantId, cancellationToken);

        if (sale == null)
        {
            _logger.LogWarning("Venda não encontrada - TenantId: {TenantId} - SaleId: {SaleId}", tenantId, command.SaleId);
            return Result<Guid>.Failure("Venda não encontrada.");
        }

        if (sale.CancelledAt != null)
        {
            _logger.LogWarning("Venda já cancelada - TenantId: {TenantId} - SaleId: {SaleId}", tenantId, sale.Id);
            return Result<Guid>.Failure("Venda já foi cancelada.");
        }

        if (sale.Status != "completed")
        {
            _logger.LogWarning("Venda não está completed - TenantId: {TenantId} - SaleId: {SaleId} - Status: {Status}", tenantId, sale.Id, sale.Status);
            return Result<Guid>.Failure("Apenas vendas completadas podem ser canceladas.");
        }

        // Load items and payments
        await _dbContext.Entry(sale).Collection(x => x.Items).LoadAsync(cancellationToken);

        var payments = await _dbContext.SalePayments
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.SaleId == sale.Id)
            .ToListAsync(cancellationToken);

        // check paid receivables before proceeding
        var receivables = await _dbContext.FinancialReceivables
            .Where(r => r.TenantId == tenantId && r.SaleId == sale.Id && r.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var receivableIds = receivables.Select(r => r.Id).ToList();
        var hasManualReceivablePayment = receivableIds.Count > 0 && await _dbContext.FinancialReceivablePayments
            .AsNoTracking()
            .AnyAsync(p => p.TenantId == tenantId && receivableIds.Contains(p.FinancialReceivableId), cancellationToken);
        var hasInstantCashPayment = payments.Any(p => string.Equals(p.Method, "cash", StringComparison.OrdinalIgnoreCase));
        var hasPaidReceivable = hasManualReceivablePayment || receivables.Any(r =>
            (r.PaidAmount > 0 || r.Status == "paid" || r.Status == "partially_paid") &&
            !(hasInstantCashPayment && r.Source == "sale" && r.InstallmentNumber == 1 && r.TotalInstallments == 1));
        if (hasPaidReceivable)
        {
            return Result<Guid>.Failure("Não é possível cancelar uma venda com recebíveis baixados/pagos. Faça o estorno financeiro das parcelas antes.");
        }

        // Check fiscal 30 minutes rules
        var doc = await _dbContext.FiscalDocuments
            .FirstOrDefaultAsync(fd => fd.TenantId == tenantId && fd.SaleId == sale.Id && fd.DeletedAt == null, cancellationToken);

        if (doc is not null)
        {
            if (string.Equals(doc.Status, "contingency_pending", StringComparison.OrdinalIgnoreCase))
            {
                return Result<Guid>.Failure("Não é possível cancelar uma venda cujo documento fiscal está em contingência pendente de transmissão.");
            }

            if (doc.AuthorizedAt.HasValue)
            {
                var diff = DateTimeOffset.UtcNow - doc.AuthorizedAt.Value;
                if (diff.TotalMinutes > 30)
                {
                    return Result<Guid>.Failure("O prazo limite de 30 minutos para cancelamento do documento fiscal simulado foi ultrapassado.");
                }
            }
        }

        // Estornar estoque
        await RestoreStockAsync(tenantId, userId, sale, cancellationToken);

        // Criar cash movements de estorno
        CreateRefundCashMovements(tenantId, userId, sale, payments);

        // Atualizar fiscal document
        if (doc is not null)
        {
            doc.Status = "cancelled_simulated";
            doc.CancelledAt = DateTimeOffset.UtcNow;
            doc.CancellationReason = request.Reason;
            doc.AuthorizedById = request.AuthorizedByUserId;
            _dbContext.FiscalDocuments.Update(doc);
        }

        // Cancelar recebíveis financeiros
        await CancelFinancialReceivablesAsync(tenantId, userId, sale, cancellationToken);

        // Atualizar status da venda
        var fromStatus = sale.Status;
        sale.Status = "cancelled";
        sale.FiscalStatus = doc is not null ? doc.Status : "none";
        sale.CancelledAt = DateTimeOffset.UtcNow;
        sale.CancelledBy = userId;
        sale.CancelReason = request.Reason;
        sale.UpdatedAt = DateTimeOffset.UtcNow;
        sale.UpdatedBy = userId;

        // Sale status history
        _dbContext.SaleStatusHistories.Add(new SaleStatusHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = sale.BranchId,
            SaleId = sale.Id,
            FromStatus = fromStatus,
            ToStatus = "cancelled",
            Reason = request.Reason,
            ChangedAt = DateTimeOffset.UtcNow,
            ChangedBy = userId,
        });

        _dbContext.Sales.Update(sale);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // 1. Commission Reversal
        if (sale.SellerUserId.HasValue)
        {
            var revCommCmd = new Commissions.Commands.ReverseCommissionCommand
            {
                TenantId = tenantId,
                BranchId = sale.BranchId,
                OriginalSaleId = sale.Id,
                SourceReturnId = null, // it's a full cancel, not a return
                AdjustmentType = "CANCEL",
                IdempotencyKey = $"COMM_CANCEL_{sale.Id}"
            };
            await _mediator.Send(revCommCmd, cancellationToken);
            
            // 2. Goals Reduction
            var goalCmd = new SalesGoals.Commands.UpdateSalesGoalProgressCommand
            {
                TenantId = tenantId,
                BranchId = sale.BranchId,
                SellerUserId = sale.SellerUserId.Value,
                Date = DateTimeOffset.UtcNow,
                DeltaAmount = -sale.TotalAmount,
                ReferenceId = sale.Id,
                ReferenceType = "CANCEL",
                IdempotencyKey = $"GOAL_CANCEL_{sale.Id}"
            };
            await _mediator.Send(goalCmd, cancellationToken);
        }

        // 3. GiftCard Reversal
        var gcRevCmd = new GiftCards.Commands.ReverseGiftCardCommand
        {
            TenantId = tenantId,
            SaleId = sale.Id,
            IdempotencyKey = $"GC_CANCEL_{sale.Id}"
        };
        await _mediator.Send(gcRevCmd, cancellationToken);

        // Audit log
        _logger.LogInformation("Venda cancelada com sucesso - TenantId: {TenantId} - SaleId: {SaleId} - CancelledBy: {CancelledBy}", 
            tenantId, sale.Id, userId);

        await tx.CommitAsync(cancellationToken);

        return Result<Guid>.Success(sale.Id);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Erro transacional ao cancelar venda {SaleId}", command.SaleId);
            return Result<Guid>.Failure(ex.Message ?? "Ocorreu um erro ao cancelar a venda.");
        }
    }

    private async Task RestoreStockAsync(Guid tenantId, Guid userId, Sale sale, CancellationToken cancellationToken)
    {
        var originals = await _dbContext.StockMovements.AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.BranchId == sale.BranchId && m.ReferenceId == sale.Id &&
                (m.ReferenceType == "sale" || m.ReferenceType == "SALE") && (m.MovementType == "SALE" || m.MovementType == "sale" || m.MovementType == "OUT") && m.PhysicalDelta < 0 && m.DeletedAt == null)
            .OrderBy(m => m.ProductId).ThenBy(m => m.WarehouseId).ThenBy(m => m.Id).ToListAsync(cancellationToken);
        if (sale.Items.Any(x => x.ProductId.HasValue) && originals.Count == 0)
            throw new InvalidOperationException("Venda sem baixa de estoque rastreável. Conciliação necessária.");
        var expected=sale.Items.Where(i=>i.ProductId.HasValue).GroupBy(i=>new{i.ProductId,i.ProductVariantId}).ToDictionary(g=>g.Key,g=>g.Sum(i=>i.Quantity));
        var recorded=originals.GroupBy(m=>new{ProductId=(Guid?)m.ProductId,m.ProductVariantId}).ToDictionary(g=>g.Key,g=>-g.Sum(m=>m.PhysicalDelta));
        if(expected.Count!=recorded.Count || expected.Any(pair=>!recorded.TryGetValue(pair.Key,out var qty)||qty!=pair.Value))
            throw new InvalidOperationException("Baixas históricas divergentes dos itens da venda. Conciliação necessária.");
        foreach (var original in originals)
        {
            if (!original.WarehouseId.HasValue)
                throw new InvalidOperationException("Baixa histórica sem depósito identificado. Conciliação necessária.");
            var exists = await _dbContext.StockBalances.AnyAsync(b =>
                b.TenantId == tenantId && b.BranchId == sale.BranchId &&
                b.WarehouseId == original.WarehouseId && b.ProductId == original.ProductId &&
                b.ProductVariantId == original.ProductVariantId && b.DeletedAt == null, cancellationToken);
            if (!exists) throw new InvalidOperationException("Saldo original de estoque não encontrado.");
            var result = await _stockMovementService.RecordMovementAsync(new OticaSaas.Application.DTOs.Inventory.StockMovementRequestDto
            {
                TenantId = tenantId, BranchId = sale.BranchId, WarehouseId = original.WarehouseId.Value,
                ProductId = original.ProductId, ProductVariantId = original.ProductVariantId,
                MovementType = OticaSaas.Domain.Constants.StockMovementTypes.SaleCancel,
                PhysicalDelta = -original.PhysicalDelta, ReferenceType = "sale", ReferenceId = sale.Id,
                SourceModule = "pdv", Reason = "Estorno da baixa original", UserId = userId,
                PostingId = $"sale_cancelled_{original.Id}", ReversalOfMovementId = original.Id,
                UnitCost = original.UnitCost, ValuationSource = original.ValuationSource
            }, cancellationToken);
            if (!result.Success) throw new InvalidOperationException(result.ErrorMessage ?? "Erro ao estornar a baixa original.");
        }
    }

    private void CreateRefundCashMovements(Guid tenantId, Guid userId, Sale sale, List<SalePayment> payments)
    {
        // Cash tender can exceed the sale total; the original change was already paid out.
        var changeRemaining=Math.Max(0,payments.Sum(p=>p.Amount)-sale.TotalAmount);
        foreach (var p in payments.OrderBy(p=>p.Id))
        {
            var isCash=p.Method.Trim().ToLowerInvariant() is "cash" or "dinheiro";
            var deduction=isCash?Math.Min(p.Amount,changeRemaining):0m;
            changeRemaining-=deduction;
            var refund=p.Amount-deduction;
            if(refund==0)continue;
            var category=isCash?"cash":"electronic";

            var cashSession = _dbContext.CashSessions.Local.FirstOrDefault(cs => cs.Id == sale.CashSessionId!.Value) 
                ?? _dbContext.CashSessions.FirstOrDefault(cs => cs.Id == sale.CashSessionId!.Value);

            if (cashSession is null) continue;

            _dbContext.CashMovements.Add(new CashMovement
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                BranchId = sale.BranchId,
                CashSessionId = sale.CashSessionId!.Value,
                Type = "out",
                Category = category,
                Amount = -refund,
                PaymentMethod=p.Method,
                CorrelationId=sale.Id,
                Description = $"Estorno de Venda {sale.SaleNumber} - Cancelamento",
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId,
                CashSession = cashSession
            });
        }
    }

    private async Task CancelFinancialReceivablesAsync(Guid tenantId, Guid userId, Sale sale, CancellationToken cancellationToken)
    {
        var receivables = await _dbContext.FinancialReceivables
            .Where(x => x.TenantId == tenantId && x.SaleId == sale.Id && x.DeletedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var r in receivables)
        {
            if (string.Equals(r.Status,"CANCELED",StringComparison.OrdinalIgnoreCase)) continue;

            r.Status = "CANCELED";
            r.UpdatedAt = DateTimeOffset.UtcNow;
            r.UpdatedBy = userId;

            _dbContext.FinancialReceivables.Update(r);
        }
    }
}
