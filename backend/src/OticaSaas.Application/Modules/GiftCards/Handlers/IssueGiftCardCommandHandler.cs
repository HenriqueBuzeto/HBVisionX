using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common.Exceptions;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.GiftCards.Handlers;

public class IssueGiftCardCommandHandler : IRequestHandler<Commands.IssueGiftCardCommand, Guid>
{
    private readonly AppDbContext _context;

    public IssueGiftCardCommandHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Guid> Handle(Commands.IssueGiftCardCommand request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0)
            throw new ValidationException("O valor do vale-presente deve ser maior que zero.");

        var existingTx = await _context.GiftCardTransactions
            .FirstOrDefaultAsync(t => t.IdempotencyKey == request.IdempotencyKey, cancellationToken);
            
        if (existingTx != null)
            return existingTx.GiftCardId; // Idempotency protected

        var giftCard = new GiftCard
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            IssuedBranchId = request.IssuedBranchId,
            RedeemScope = request.RedeemScope,
            OriginalBalance = request.Amount,
            AvailableBalance = request.Amount,
            ValidUntil = request.ValidUntil,
            BuyerCustomerId = request.BuyerCustomerId,
            BeneficiaryCustomerId = request.BeneficiaryCustomerId,
            Message = request.Message,
            Code = GenerateSecureCode(),
            Status = "ACTIVE"
        };
        
        var tx = new GiftCardTransaction
        {
            Id = Guid.NewGuid(),
            GiftCardId = giftCard.Id,
            TenantId = request.TenantId,
            BranchId = request.IssuedBranchId,
            TransactionType = "ISSUE",
            Amount = request.Amount,
            BalanceAfter = request.Amount,
            Reason = "Emissão Inicial",
            IdempotencyKey = request.IdempotencyKey
        };

        _context.GiftCards.Add(giftCard);
        _context.GiftCardTransactions.Add(tx);

        await _context.SaveChangesAsync(cancellationToken);

        return giftCard.Id;
    }

    private string GenerateSecureCode()
    {
        // Simple secure string for business requirement. e.g., 12-char alphanumeric
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // Removed confusing chars like I, O, 1, 0
        var data = new byte[12];
        using (var crypto = RandomNumberGenerator.Create())
        {
            crypto.GetBytes(data);
        }
        var result = new StringBuilder(12);
        foreach (var b in data)
        {
            result.Append(chars[b % chars.Length]);
        }
        return result.ToString();
    }
}
