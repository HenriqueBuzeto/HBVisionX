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

        var validOrigins = new[] { "PAID_SALE", "RETURN_CREDIT", "PROMOTIONAL", "MANUAL_BACKED" };
        var origin = string.IsNullOrWhiteSpace(request.OriginType) ? "PAID_SALE" : request.OriginType.Trim().ToUpperInvariant();
        if (!validOrigins.Contains(origin))
        {
            throw new ValidationException($"Origem/lastro financeiro inválido: '{request.OriginType}'. Válidos: {string.Join(", ", validOrigins)}.");
        }

        // Validação estrita do lastro financeiro real conforme modalidade (P0-01)
        if (origin == "PAID_SALE")
        {
            if (!request.OriginReferenceId.HasValue || request.OriginReferenceId.Value == Guid.Empty)
            {
                throw new ValidationException("Emissões originadas de venda (PAID_SALE) exigem OriginReferenceId apontando para a venda faturada.");
            }

            var sale = await _context.Sales
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == request.OriginReferenceId.Value && s.TenantId == request.TenantId, cancellationToken);

            if (sale == null)
            {
                throw new ValidationException($"Venda de origem '{request.OriginReferenceId.Value}' não encontrada no tenant.");
            }

            if (!string.Equals(sale.Status, "completed", StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationException($"Venda de origem '{sale.SaleNumber ?? sale.Id.ToString()}' não está com status 'completed' (Status atual: {sale.Status}).");
            }

            if (sale.BranchId != request.IssuedBranchId)
            {
                throw new ValidationException($"A filial da emissão ({request.IssuedBranchId}) diverge da filial da venda faturada ({sale.BranchId}).");
            }

            var totalPaid = await _context.SalePayments
                .AsNoTracking()
                .Where(sp => sp.TenantId == request.TenantId && sp.SaleId == sale.Id)
                .SumAsync(sp => sp.Amount, cancellationToken);
            if (totalPaid < request.Amount)
            {
                throw new ValidationException($"O total pago na venda (R$ {totalPaid:F2}) é inferior ao valor do vale-presente a emitir (R$ {request.Amount:F2}).");
            }

            // Verificar se esta venda já lastreou emissões anteriores que esgotam o valor pago
            var previouslyIssuedForSale = await _context.GiftCardTransactions
                .AsNoTracking()
                .Where(t => t.TenantId == request.TenantId && t.SaleId == sale.Id && t.TransactionType == "ISSUE")
                .SumAsync(t => t.Amount, cancellationToken);

            if (previouslyIssuedForSale + request.Amount > totalPaid)
            {
                throw new ValidationException($"Limite de lastro excedido para a venda {sale.SaleNumber}. Total pago: R$ {totalPaid:F2}, já emitido: R$ {previouslyIssuedForSale:F2}, tentando emitir: R$ {request.Amount:F2}.");
            }
        }
        else if (origin == "RETURN_CREDIT")
        {
            if (!request.OriginReferenceId.HasValue || request.OriginReferenceId.Value == Guid.Empty)
            {
                throw new ValidationException("Emissões originadas de devolução (RETURN_CREDIT) exigem OriginReferenceId apontando para o registro de devolução.");
            }

            var ret = await _context.Returns
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == request.OriginReferenceId.Value && r.TenantId == request.TenantId, cancellationToken);

            if (ret == null)
            {
                throw new ValidationException($"Devolução de origem '{request.OriginReferenceId.Value}' não encontrada no tenant.");
            }

            if (ret.Status != Domain.Constants.ReturnStatus.Completed && ret.Status != Domain.Constants.ReturnStatus.Approved)
            {
                throw new ValidationException($"Devolução de origem não está aprovada/concluída (Status: {ret.Status}).");
            }

            if (request.Amount > ret.TotalRefundAmount)
            {
                throw new ValidationException($"O valor do vale (R$ {request.Amount:F2}) excede o crédito da devolução (R$ {ret.TotalRefundAmount:F2}).");
            }

            // Impedir emissão duplicada sobre a mesma devolução
            var alreadyIssuedForReturn = await _context.GiftCardTransactions
                .AsNoTracking()
                .AnyAsync(t => t.TenantId == request.TenantId && t.Reason != null && t.Reason.Contains(ret.Id.ToString()), cancellationToken);

            if (alreadyIssuedForReturn)
            {
                throw new ValidationException($"Já foi emitido vale-presente com lastro na devolução {ret.ReturnNumber ?? ret.Id.ToString()}.");
            }
        }
        else if (origin == "PROMOTIONAL")
        {
            if (string.IsNullOrWhiteSpace(request.Justification))
            {
                throw new ValidationException("Emissões promocionais exigem justificativa formal de concessão da diretoria.");
            }
        }
        else if (origin == "MANUAL_BACKED")
        {
            if (string.IsNullOrWhiteSpace(request.Justification))
            {
                throw new ValidationException("Aporte manual auditado (MANUAL_BACKED) exige justificativa ou referência de documento formal de aprovação.");
            }
        }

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
        
        var reason = $"Emissão ({origin})" 
            + (request.OriginReferenceId.HasValue ? $" [Ref:{request.OriginReferenceId.Value}]" : "")
            + (!string.IsNullOrWhiteSpace(request.Justification) ? $": {request.Justification}" : "");
        var tx = new GiftCardTransaction
        {
            Id = Guid.NewGuid(),
            GiftCardId = giftCard.Id,
            TenantId = request.TenantId,
            BranchId = request.IssuedBranchId,
            SaleId = origin == "PAID_SALE" ? request.OriginReferenceId : null,
            TransactionType = "ISSUE",
            Amount = request.Amount,
            BalanceAfter = request.Amount,
            Reason = reason,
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
