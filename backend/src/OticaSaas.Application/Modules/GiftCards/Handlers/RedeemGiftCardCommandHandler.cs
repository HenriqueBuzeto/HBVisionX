using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.GiftCards.Handlers;

public class RedeemGiftCardCommandHandler : IRequestHandler<Commands.RedeemGiftCardCommand, Unit>
{
    private readonly AppDbContext _context;

    public RedeemGiftCardCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Unit> Handle(Commands.RedeemGiftCardCommand request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
            throw new ValidationException("O valor de resgate deve ser maior que zero.");

        var existingTx = await _context.GiftCardTransactions
            .FirstOrDefaultAsync(t => t.IdempotencyKey == request.IdempotencyKey, cancellationToken);
            
        if (existingTx != null)
            return Unit.Value;

        // Note: Using FOR UPDATE in a real scenario for row-level locking or rely strictly on EF OCC versioning
        var giftCard = await _context.GiftCards
            .FirstOrDefaultAsync(g => g.TenantId == request.TenantId && g.Code == request.Code, cancellationToken);
            
        if (giftCard == null)
            throw new ValidationException("Código de Vale-presente inválido.");
            
        if (giftCard.Status != "ACTIVE")
            throw new ValidationException($"O Vale-presente não está ativo. Status atual: {giftCard.Status}");
            
        if (giftCard.ValidUntil.HasValue && giftCard.ValidUntil.Value < DateTimeOffset.UtcNow)
            throw new ValidationException("O Vale-presente está expirado.");

        if (giftCard.RedeemScope == "BRANCH" && giftCard.IssuedBranchId != request.RedeemingBranchId)
            throw new ValidationException("Este Vale-presente só pode ser resgatado na filial de emissão.");

        if (giftCard.AvailableBalance < request.Amount)
            throw new ValidationException($"Saldo insuficiente. Saldo disponível: R$ {giftCard.AvailableBalance}");

        // Perform the redeem
        giftCard.AvailableBalance -= request.Amount;
        giftCard.Version++;
        
        if (giftCard.AvailableBalance == 0)
        {
            giftCard.Status = "DEPLETED";
        }
        
        var tx = new GiftCardTransaction
        {
            Id = Guid.NewGuid(),
            GiftCardId = giftCard.Id,
            TenantId = request.TenantId,
            BranchId = request.RedeemingBranchId,
            TransactionType = "REDEEM",
            Amount = -request.Amount, // Negative for redemption
            BalanceAfter = giftCard.AvailableBalance,
            SaleId = request.SaleId,
            Reason = $"Resgate parcial/total na Venda",
            IdempotencyKey = request.IdempotencyKey
        };

        _context.GiftCardTransactions.Add(tx);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ValidationException("Ocorreu um conflito no resgate do Vale-presente. Saldo possivelmente foi consumido simultaneamente.");
        }

        return Unit.Value;
    }
}
