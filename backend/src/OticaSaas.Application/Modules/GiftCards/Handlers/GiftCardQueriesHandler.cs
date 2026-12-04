using MediatR;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Modules.GiftCards.DTOs;
using OticaSaas.Application.Modules.GiftCards.Queries;
using OticaSaas.Infrastructure.Persistence;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OticaSaas.Application.Modules.GiftCards.Handlers;

public sealed class GiftCardQueriesHandler :
    IRequestHandler<GetGiftCardsSummaryQuery, GiftCardSummaryDto>,
    IRequestHandler<GetGiftCardByIdQuery, GiftCardDetailDto?>,
    IRequestHandler<CheckGiftCardBalanceQuery, GiftCardDetailDto?>
{
    private readonly AppDbContext _context;

    public GiftCardQueriesHandler(AppDbContext context)
    {
        _context = context;
    }

    public async Task<GiftCardSummaryDto> Handle(GetGiftCardsSummaryQuery request, CancellationToken cancellationToken)
    {
        var q = _context.GiftCards
            .AsNoTracking()
            .Where(g => g.TenantId == request.TenantId && g.DeletedAt == null);

        if (request.BranchId.HasValue && request.BranchId.Value != Guid.Empty)
        {
            q = q.Where(g => g.IssuedBranchId == request.BranchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Status) && request.Status != "ALL")
        {
            q = q.Where(g => g.Status == request.Status);
        }

        var list = await q.OrderByDescending(g => g.CreatedAt).ToListAsync(cancellationToken);

        // Fetch customer names for buyer and beneficiary in bulk
        var customerIds = list
            .SelectMany(g => new[] { g.BuyerCustomerId, g.BeneficiaryCustomerId })
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var customerNames = await _context.Customers
            .AsNoTracking()
            .Where(c => customerIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        // Transactions aggregations
        var tenantTxs = await _context.GiftCardTransactions
            .AsNoTracking()
            .Where(t => t.TenantId == request.TenantId && t.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var totalIssued = tenantTxs.Where(t => t.TransactionType == "ISSUE").Sum(t => t.Amount);
        var totalRedeemed = Math.Abs(tenantTxs.Where(t => t.TransactionType == "REDEEM").Sum(t => t.Amount));
        var totalRedemptionsCount = tenantTxs.Count(t => t.TransactionType == "REDEEM");

        var items = list.Select(g =>
        {
            customerNames.TryGetValue(g.BuyerCustomerId ?? Guid.Empty, out var buyerName);
            customerNames.TryGetValue(g.BeneficiaryCustomerId ?? Guid.Empty, out var beneName);

            return new GiftCardListItemDto
            {
                Id = g.Id,
                Code = g.Code,
                MaskedCode = g.MaskedCode,
                IssuedBranchId = g.IssuedBranchId,
                RedeemScope = g.RedeemScope,
                OriginalBalance = g.OriginalBalance,
                AvailableBalance = g.AvailableBalance,
                Status = g.Status,
                ValidUntil = g.ValidUntil,
                BuyerCustomerId = g.BuyerCustomerId,
                BuyerCustomerName = buyerName,
                BeneficiaryCustomerId = g.BeneficiaryCustomerId,
                BeneficiaryCustomerName = beneName,
                Message = g.Message,
                CreatedAt = g.CreatedAt
            };
        }).ToList();

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLower();
            items = items.Where(i =>
                i.Code.ToLower().Contains(term) ||
                i.MaskedCode.ToLower().Contains(term) ||
                (i.BuyerCustomerName != null && i.BuyerCustomerName.ToLower().Contains(term)) ||
                (i.BeneficiaryCustomerName != null && i.BeneficiaryCustomerName.ToLower().Contains(term))
            ).ToList();
        }

        var activeCount = list.Count(g => g.Status == "ACTIVE");
        var totalAvailable = list.Where(g => g.Status == "ACTIVE").Sum(g => g.AvailableBalance);
        var blockedOrCancelled = list.Count(g => g.Status == "CANCELLED" || g.Status == "EXPIRED");

        return new GiftCardSummaryDto
        {
            ActiveGiftCardsCount = activeCount,
            TotalAvailableBalance = totalAvailable,
            TotalIssuedAmount = totalIssued,
            TotalRedeemedAmount = totalRedeemed,
            BlockedOrCancelledCount = blockedOrCancelled,
            TotalRedemptionsCount = totalRedemptionsCount,
            Items = items
        };
    }

    public async Task<GiftCardDetailDto?> Handle(GetGiftCardByIdQuery request, CancellationToken cancellationToken)
    {
        var g = await _context.GiftCards
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.GiftCardId && x.TenantId == request.TenantId && x.DeletedAt == null, cancellationToken);

        if (g == null) return null;

        string? buyerName = null;
        if (g.BuyerCustomerId.HasValue)
        {
            buyerName = await _context.Customers
                .Where(c => c.Id == g.BuyerCustomerId.Value)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        string? beneName = null;
        if (g.BeneficiaryCustomerId.HasValue)
        {
            beneName = await _context.Customers
                .Where(c => c.Id == g.BeneficiaryCustomerId.Value)
                .Select(c => c.Name)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var txs = await _context.GiftCardTransactions
            .AsNoTracking()
            .Where(t => t.GiftCardId == g.Id && t.TenantId == request.TenantId && t.DeletedAt == null)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new GiftCardTransactionItemDto
            {
                Id = t.Id,
                TransactionType = t.TransactionType,
                Amount = t.Amount,
                BalanceAfter = t.BalanceAfter,
                SaleId = t.SaleId,
                Reason = t.Reason,
                BranchId = t.BranchId,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new GiftCardDetailDto
        {
            Id = g.Id,
            Code = g.Code,
            MaskedCode = g.MaskedCode,
            IssuedBranchId = g.IssuedBranchId,
            RedeemScope = g.RedeemScope,
            OriginalBalance = g.OriginalBalance,
            AvailableBalance = g.AvailableBalance,
            Status = g.Status,
            ValidUntil = g.ValidUntil,
            BuyerCustomerId = g.BuyerCustomerId,
            BuyerCustomerName = buyerName,
            BeneficiaryCustomerId = g.BeneficiaryCustomerId,
            BeneficiaryCustomerName = beneName,
            Message = g.Message,
            Version = g.Version,
            CreatedAt = g.CreatedAt,
            Transactions = txs
        };
    }

    public async Task<GiftCardDetailDto?> Handle(CheckGiftCardBalanceQuery request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim();
        var g = await _context.GiftCards
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Code == code && x.TenantId == request.TenantId && x.DeletedAt == null, cancellationToken);

        if (g == null) return null;

        return new GiftCardDetailDto
        {
            Id = g.Id,
            Code = g.Code,
            MaskedCode = g.MaskedCode,
            IssuedBranchId = g.IssuedBranchId,
            RedeemScope = g.RedeemScope,
            OriginalBalance = g.OriginalBalance,
            AvailableBalance = g.AvailableBalance,
            Status = g.Status,
            ValidUntil = g.ValidUntil,
            Version = g.Version,
            CreatedAt = g.CreatedAt
        };
    }
}

