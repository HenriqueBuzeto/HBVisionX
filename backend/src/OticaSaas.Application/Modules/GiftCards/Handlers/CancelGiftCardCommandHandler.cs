using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Application.Modules.GiftCards.Commands;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.GiftCards.Handlers;

public sealed class CancelGiftCardCommandHandler : IRequestHandler<CancelGiftCardCommand, Unit>
{
    private readonly AppDbContext _context;

    public CancelGiftCardCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(CancelGiftCardCommand request, CancellationToken cancellationToken)
    {
        var existingTx = await _context.GiftCardTransactions
            .FirstOrDefaultAsync(t => t.IdempotencyKey == request.IdempotencyKey, cancellationToken);

        if (existingTx != null)
            return Unit.Value;

        var giftCard = await _context.GiftCards
            .FirstOrDefaultAsync(g => g.Id == request.GiftCardId && g.TenantId == request.TenantId, cancellationToken);

        if (giftCard == null)
            throw new NotFoundException(nameof(GiftCard), request.GiftCardId);

        var action = string.IsNullOrWhiteSpace(request.ActionType) ? "BLOCK" : request.ActionType.Trim().ToUpperInvariant();

        if (action == "BLOCK")
        {
            // Bloqueio preventivo (perda física, suspeita de fraude, furto): preserva o saldo legítimo do cliente
            if (giftCard.Status == "BLOCKED")
                return Unit.Value;

            giftCard.Status = "BLOCKED";
            giftCard.Version++;

            var txBlock = new GiftCardTransaction
            {
                Id = Guid.NewGuid(),
                GiftCardId = giftCard.Id,
                TenantId = request.TenantId,
                BranchId = giftCard.IssuedBranchId,
                TransactionType = "BLOCK",
                Amount = 0, // Não extingue saldo
                BalanceAfter = giftCard.AvailableBalance,
                Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Bloqueio preventivo de instrumento (saldo preservado)" : request.Reason,
                IdempotencyKey = request.IdempotencyKey
            };

            _context.GiftCardTransactions.Add(txBlock);
        }
        else if (action == "CANCEL")
        {
            if (giftCard.Status == "CANCELLED")
                return Unit.Value;

            // Se ainda possuir saldo positivo, exige comprovação formal de liquidação financeira (P0-04)
            if (giftCard.AvailableBalance > 0)
            {
                var validModes = new[] { "REFUND_CASH", "TRANSFERRED_NEW_CARD", "FORFEIT_FRAUD" };
                var mode = string.IsNullOrWhiteSpace(request.SettlementMode) ? "" : request.SettlementMode.Trim().ToUpperInvariant();

                if (!validModes.Contains(mode))
                {
                    throw new ValidationException($"Cancelamento com saldo remanescente (R$ {giftCard.AvailableBalance:F2}) requer modalidade de liquidação financeira formal ('REFUND_CASH', 'TRANSFERRED_NEW_CARD', 'FORFEIT_FRAUD').");
                }

                if (string.IsNullOrWhiteSpace(request.Reason))
                {
                    throw new ValidationException("Cancelamento definitivo de vale com saldo positivo exige justificativa circunstanciada.");
                }
            }

            var cancelledBalance = giftCard.AvailableBalance;
            giftCard.AvailableBalance = 0;
            giftCard.Status = "CANCELLED";
            giftCard.Version++;

            var tx = new GiftCardTransaction
            {
                Id = Guid.NewGuid(),
                GiftCardId = giftCard.Id,
                TenantId = request.TenantId,
                BranchId = giftCard.IssuedBranchId,
                TransactionType = "CANCEL",
                Amount = -cancelledBalance,
                BalanceAfter = 0,
                Reason = string.IsNullOrWhiteSpace(request.Reason) ? "Cancelamento administrativo" : request.Reason,
                IdempotencyKey = request.IdempotencyKey
            };

            _context.GiftCardTransactions.Add(tx);
        }
        else
        {
            throw new ValidationException($"Ação inválida: '{request.ActionType}'. Válidas: 'BLOCK', 'CANCEL'.");
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ValidationException("Ocorreu um conflito ao cancelar o Vale-presente.");
        }

        return Unit.Value;
    }
}

