using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Services.Purchases;

public class PurchaseReceiptManualApprovalService : IPurchaseReceiptManualApprovalService
{
    private readonly AppDbContext _context;

    public PurchaseReceiptManualApprovalService(AppDbContext context)
    {
        _context = context;
    }

    public async Task RequestApprovalAsync(Guid receiptId, Guid userId, string reason, CancellationToken cancellationToken)
    {
        var receipt = await _context.PurchaseReceipts
            .FirstOrDefaultAsync(r => r.Id == receiptId, cancellationToken);

        if (receipt == null) throw new InvalidOperationException("Recebimento não encontrado.");
        if (receipt.Status != PurchaseReceiptStatus.Draft)
            throw new InvalidOperationException("Somente rascunhos podem solicitar aprovação manual.");

        // Invalidate active manual approvals
        var active = await _context.PurchaseReceiptManualApprovals
            .Where(a => a.PurchaseReceiptId == receiptId && a.Status == "PENDING")
            .ToListAsync(cancellationToken);

        foreach (var act in active)
        {
            act.Status = "INVALIDATED";
            act.InvalidatedAt = DateTimeOffset.UtcNow;
            act.InvalidatedBy = userId;
            act.InvalidationReason = "Nova solicitação gerada.";
        }

        var approval = new PurchaseReceiptManualApproval
        {
            TenantId = receipt.TenantId,
            BranchId = receipt.BranchId,
            PurchaseReceiptId = receiptId,
            ReceiptVersion = receipt.Version,
            Status = "PENDING",
            RequestedBy = userId,
            RequestedAt = DateTimeOffset.UtcNow,
            RequestReason = reason
        };

        receipt.Status = PurchaseReceiptStatus.AwaitingManualApproval;

        _context.PurchaseReceiptManualApprovals.Add(approval);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task ApproveAsync(Guid receiptId, Guid userId, string reason, CancellationToken cancellationToken)
    {
        var receipt = await _context.PurchaseReceipts
            .FirstOrDefaultAsync(r => r.Id == receiptId, cancellationToken);

        if (receipt == null) throw new InvalidOperationException("Recebimento não encontrado.");
        if (receipt.Status != PurchaseReceiptStatus.AwaitingManualApproval)
            throw new InvalidOperationException("Recebimento não está aguardando aprovação.");

        var approval = await _context.PurchaseReceiptManualApprovals
            .FirstOrDefaultAsync(a => a.PurchaseReceiptId == receiptId && a.Status == "PENDING", cancellationToken);

        if (approval == null) throw new InvalidOperationException("Nenhuma solicitação de aprovação pendente encontrada.");

        if (approval.RequestedBy == userId)
            throw new InvalidOperationException("O solicitante não pode aprovar a própria entrada manual.");

        approval.Status = "APPROVED";
        approval.DecidedBy = userId;
        approval.DecidedAt = DateTimeOffset.UtcNow;
        approval.DecisionReason = reason;

        receipt.Status = PurchaseReceiptStatus.InConference;

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RejectAsync(Guid receiptId, Guid userId, string reason, CancellationToken cancellationToken)
    {
        var receipt = await _context.PurchaseReceipts
            .FirstOrDefaultAsync(r => r.Id == receiptId, cancellationToken);

        if (receipt == null) throw new InvalidOperationException("Recebimento não encontrado.");
        if (receipt.Status != PurchaseReceiptStatus.AwaitingManualApproval)
            throw new InvalidOperationException("Recebimento não está aguardando aprovação.");

        var approval = await _context.PurchaseReceiptManualApprovals
            .FirstOrDefaultAsync(a => a.PurchaseReceiptId == receiptId && a.Status == "PENDING", cancellationToken);

        if (approval == null) throw new InvalidOperationException("Nenhuma solicitação de aprovação pendente encontrada.");

        approval.Status = "REJECTED";
        approval.DecidedBy = userId;
        approval.DecidedAt = DateTimeOffset.UtcNow;
        approval.DecisionReason = reason;

        receipt.Status = PurchaseReceiptStatus.Canceled;

        await _context.SaveChangesAsync(cancellationToken);
    }
}
