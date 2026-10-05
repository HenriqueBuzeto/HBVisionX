using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.GiftCards.Handlers;

public class ReverseGiftCardCommandHandler : IRequestHandler<Commands.ReverseGiftCardCommand, Unit>
{
    private readonly AppDbContext _context;

    public ReverseGiftCardCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(Commands.ReverseGiftCardCommand request, CancellationToken cancellationToken)
    {
        var existingReversal = await _context.GiftCardTransactions
            .FirstOrDefaultAsync(t => t.IdempotencyKey == request.IdempotencyKey, cancellationToken);
            
        if (existingReversal != null)
            return Unit.Value;

        // Find all REDEEM transactions for this Sale
        var redeemTxs = await _context.GiftCardTransactions
            .Where(t => t.TenantId == request.TenantId && t.SaleId == request.SaleId && t.TransactionType == "REDEEM")
            .ToListAsync(cancellationToken);
            
        if (!redeemTxs.Any())
            return Unit.Value;

        foreach (var redeemTx in redeemTxs)
        {
            var giftCard = await _context.GiftCards.FindAsync(new object[] { redeemTx.GiftCardId }, cancellationToken);
            if (giftCard != null)
            {
                var returnAmount = Math.Abs(redeemTx.Amount); // Amount was negative
                
                giftCard.AvailableBalance += returnAmount;
                giftCard.Version++;
                
                if (giftCard.Status == "DEPLETED")
                {
                    giftCard.Status = "ACTIVE";
                }
                
                var tx = new GiftCardTransaction
                {
                    Id = Guid.NewGuid(),
                    GiftCardId = giftCard.Id,
                    TenantId = request.TenantId,
                    BranchId = redeemTx.BranchId, // Reversal happens at the same branch logically
                    TransactionType = "REVERSAL",
                    Amount = returnAmount, // Positive for returning balance
                    BalanceAfter = giftCard.AvailableBalance,
                    SaleId = request.SaleId,
                    Reason = $"Estorno de resgate por cancelamento de venda",
                    IdempotencyKey = $"{request.IdempotencyKey}_{redeemTx.Id}" // ensure uniqueness per redeemed card
                };
                
                _context.GiftCardTransactions.Add(tx);
            }
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ValidationException("Ocorreu um conflito ao restaurar o saldo do Vale-presente.");
        }

        return Unit.Value;
    }
}
