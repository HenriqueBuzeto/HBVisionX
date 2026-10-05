using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases;

public sealed class PurchaseOrderApprovalService : IPurchaseOrderApprovalService
{
    private readonly AppDbContext _db;
    private readonly IPurchaseOrderSnapshotHasher _hasher;
    private readonly IPurchaseApprovalPolicyService _policyService;

    public PurchaseOrderApprovalService(
        AppDbContext db,
        IPurchaseOrderSnapshotHasher hasher,
        IPurchaseApprovalPolicyService policyService)
    {
        _db = db;
        _hasher = hasher;
        _policyService = policyService;
    }

    public async Task SubmitForApprovalAsync(Guid orderId, Guid userId, CancellationToken cancellationToken)
    {
        // Executado em transação única
        using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var order = await _db.PurchaseOrders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

            if (order == null) throw new KeyNotFoundException("Pedido de compra não encontrado.");

            order.RecalculateTotals();
            order.SubmitForApproval(userId);

            // 1. Gera o hash canônico
            var hash = _hasher.GenerateSnapshotHash(order);
            order.OrderSnapshotHash = hash;

            // 2. Resolve as políticas de alçada vigentes
            var plan = await _policyService.GetApprovalPlanAsync(order.TenantId, order.BranchId, order.TotalAmount, userId, cancellationToken);

            // 3. Congela o plano de alçadas persistindo as etapas como registros PENDING
            foreach (var lvl in plan.Levels)
            {
                var step = new PurchaseOrderApproval
                {
                    TenantId = order.TenantId,
                    PurchaseOrderId = order.Id,
                    Decision = "PENDING",
                    ApprovalLevel = lvl.Level,
                    Sequence = lvl.Sequence,
                    RequiredRole = lvl.RequiredRole,
                    ApprovalLimit = lvl.MaximumAmount,
                    OrderVersion = order.Version,
                    OrderSnapshotHash = hash,
                    RequiresDistinctApprover = lvl.RequiresDistinctApprover,
                    AllowsOwnApproval = lvl.AllowsOwnApproval,
                    DecidedBy = Guid.Empty,
                    DecidedAt = DateTimeOffset.UtcNow
                };
                _db.PurchaseOrderApprovals.Add(step);
            }

            // 4. Grava a transição no histórico
            _db.PurchaseOrderStatusHistories.Add(new PurchaseOrderStatusHistory
            {
                TenantId = order.TenantId,
                PurchaseOrderId = order.Id,
                PreviousStatus = PurchaseOrderStatus.Draft.ToString(),
                NextStatus = PurchaseOrderStatus.PendingApproval.ToString(),
                ChangedBy = userId,
                ChangedAt = DateTimeOffset.UtcNow,
                Reason = "Submetido para aprovação com alçada congelada"
            });

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task ApproveAsync(Guid orderId, Guid userId, string? reason, CancellationToken cancellationToken)
    {
        using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var order = await _db.PurchaseOrders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

            if (order == null) throw new KeyNotFoundException("Pedido de compra não encontrado.");

            // Busca os passos congelados do ciclo ativo (versão correspondente ao snapshot)
            var steps = await _db.PurchaseOrderApprovals
                .Where(a => a.PurchaseOrderId == orderId && a.OrderVersion == order.Version && a.InvalidatedAt == null)
                .ToListAsync(cancellationToken);

            if (!steps.Any())
            {
                throw new InvalidOperationException("Nenhum plano de alçadas congelado encontrado para o ciclo atual do pedido.");
            }

            // Encontra o próximo passo pendente (menor nível e menor sequência)
            var nextStep = steps
                .Where(s => s.Decision == "PENDING")
                .OrderBy(s => s.ApprovalLevel)
                .ThenBy(s => s.Sequence)
                .FirstOrDefault();

            if (nextStep == null)
            {
                throw new InvalidOperationException("Todos os níveis de aprovação para este pedido já foram satisfeitos.");
            }

            // Valida autoaprovação baseada no passo congelado
            if (order.BuyerId == userId && !nextStep.AllowsOwnApproval)
            {
                throw new InvalidOperationException("Regra de alçada proíbe autoaprovação para este nível.");
            }

            // Valida aprovadores distintos no mesmo ciclo
            if (nextStep.RequiresDistinctApprover && steps.Any(s => s.Decision == "APPROVED" && s.DecidedBy == userId))
            {
                throw new InvalidOperationException("Aprovador já validou um nível anterior deste ciclo.");
            }

            // Atualiza o passo congelado para APPROVED
            nextStep.Decision = "APPROVED";
            nextStep.DecidedBy = userId;
            nextStep.DecidedAt = DateTimeOffset.UtcNow;
            nextStep.Reason = reason;

            // Incrementa versão do pedido a cada alteração de estado parcial/total
            var oldStatus = order.Status.ToString();
            order.Version++; 

            // Verifica se todas as alçadas foram aprovadas
            var allStepsApproved = steps.All(s => s.Decision == "APPROVED");

            if (allStepsApproved)
            {
                order.Status = PurchaseOrderStatus.Approved;

                _db.PurchaseOrderStatusHistories.Add(new PurchaseOrderStatusHistory
                {
                    TenantId = order.TenantId,
                    PurchaseOrderId = order.Id,
                    PreviousStatus = oldStatus,
                    NextStatus = PurchaseOrderStatus.Approved.ToString(),
                    ChangedBy = userId,
                    ChangedAt = DateTimeOffset.UtcNow,
                    Reason = "Aprovação final de todas as alçadas concluída"
                });
            }
            else
            {
                // Registra decisão parcial no histórico
                _db.PurchaseOrderStatusHistories.Add(new PurchaseOrderStatusHistory
                {
                    TenantId = order.TenantId,
                    PurchaseOrderId = order.Id,
                    PreviousStatus = oldStatus,
                    NextStatus = PurchaseOrderStatus.PendingApproval.ToString(),
                    ChangedBy = userId,
                    ChangedAt = DateTimeOffset.UtcNow,
                    Reason = $"Aprovação nível {nextStep.ApprovalLevel} registrada por {userId}"
                });
            }

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task RejectAsync(Guid orderId, Guid userId, string reason, CancellationToken cancellationToken)
    {
        using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var order = await _db.PurchaseOrders
                .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

            if (order == null) throw new KeyNotFoundException("Pedido de compra não encontrado.");

            var oldStatus = order.Status.ToString();
            order.Reject(userId, reason);
            order.Version++;

            // Registra a decisão de rejeição
            _db.PurchaseOrderApprovals.Add(new PurchaseOrderApproval
            {
                TenantId = order.TenantId,
                PurchaseOrderId = order.Id,
                Decision = "REJECTED",
                ApprovalLevel = 1,
                Sequence = 1,
                OrderVersion = order.Version,
                OrderSnapshotHash = order.OrderSnapshotHash ?? string.Empty,
                DecidedBy = userId,
                DecidedAt = DateTimeOffset.UtcNow,
                Reason = reason
            });

            _db.PurchaseOrderStatusHistories.Add(new PurchaseOrderStatusHistory
            {
                TenantId = order.TenantId,
                PurchaseOrderId = order.Id,
                PreviousStatus = oldStatus,
                NextStatus = PurchaseOrderStatus.Rejected.ToString(),
                ChangedBy = userId,
                ChangedAt = DateTimeOffset.UtcNow,
                Reason = $"Pedido Rejeitado: {reason}"
            });

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task ReturnForCorrectionAsync(Guid orderId, Guid userId, string reason, CancellationToken cancellationToken)
    {
        using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var order = await _db.PurchaseOrders
                .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

            if (order == null) throw new KeyNotFoundException("Pedido de compra não encontrado.");

            var oldStatus = order.Status.ToString();
            order.ReturnForCorrection(userId, reason);
            order.Version++;

            // Invalida decisões de aprovação anteriores ativas
            var activeApprovals = await _db.PurchaseOrderApprovals
                .Where(a => a.PurchaseOrderId == orderId && a.InvalidatedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var approval in activeApprovals)
            {
                approval.InvalidatedAt = DateTimeOffset.UtcNow;
                approval.InvalidatedBy = userId;
                approval.InvalidationReason = $"Devolvido para correção: {reason}";
            }

            _db.PurchaseOrderStatusHistories.Add(new PurchaseOrderStatusHistory
            {
                TenantId = order.TenantId,
                PurchaseOrderId = order.Id,
                PreviousStatus = oldStatus,
                NextStatus = PurchaseOrderStatus.ReturnedForCorrection.ToString(),
                ChangedBy = userId,
                ChangedAt = DateTimeOffset.UtcNow,
                Reason = $"Devolvido para correção: {reason}"
            });

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
