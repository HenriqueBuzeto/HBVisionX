using System;
using System.Collections.Generic;

namespace OticaSaas.Application.Modules.GiftCards.DTOs;

public sealed class GiftCardSummaryDto
{
    public int ActiveGiftCardsCount { get; init; }
    public decimal TotalAvailableBalance { get; init; }
    public decimal TotalIssuedAmount { get; init; }
    public decimal TotalRedeemedAmount { get; init; }
    public int BlockedOrCancelledCount { get; init; }
    public int TotalRedemptionsCount { get; init; }
    public List<GiftCardListItemDto> Items { get; init; } = [];
}

public sealed class GiftCardListItemDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string MaskedCode { get; init; } = string.Empty;
    public Guid IssuedBranchId { get; init; }
    public string RedeemScope { get; init; } = "TENANT";
    public decimal OriginalBalance { get; init; }
    public decimal AvailableBalance { get; init; }
    public string Status { get; init; } = "ACTIVE"; // ACTIVE, DEPLETED, EXPIRED, CANCELLED
    public DateTimeOffset? ValidUntil { get; init; }
    public Guid? BuyerCustomerId { get; init; }
    public string? BuyerCustomerName { get; init; }
    public Guid? BeneficiaryCustomerId { get; init; }
    public string? BeneficiaryCustomerName { get; init; }
    public string? Message { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

public sealed class GiftCardDetailDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string MaskedCode { get; init; } = string.Empty;
    public Guid IssuedBranchId { get; init; }
    public string RedeemScope { get; init; } = "TENANT";
    public decimal OriginalBalance { get; init; }
    public decimal AvailableBalance { get; init; }
    public string Status { get; init; } = "ACTIVE";
    public DateTimeOffset? ValidUntil { get; init; }
    public Guid? BuyerCustomerId { get; init; }
    public string? BuyerCustomerName { get; init; }
    public Guid? BeneficiaryCustomerId { get; init; }
    public string? BeneficiaryCustomerName { get; init; }
    public string? Message { get; init; }
    public long Version { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public List<GiftCardTransactionItemDto> Transactions { get; init; } = [];
}

public sealed class GiftCardTransactionItemDto
{
    public Guid Id { get; init; }
    public string TransactionType { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public decimal BalanceAfter { get; init; }
    public Guid? SaleId { get; init; }
    public string? Reason { get; init; }
    public Guid? BranchId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

