using MediatR;
using OticaSaas.Application.Modules.GiftCards.DTOs;
using System;

namespace OticaSaas.Application.Modules.GiftCards.Queries;

public sealed record GetGiftCardsSummaryQuery(
    Guid TenantId,
    Guid? BranchId,
    string? Status,
    string? SearchTerm
) : IRequest<GiftCardSummaryDto>;

public sealed record GetGiftCardByIdQuery(
    Guid TenantId,
    Guid GiftCardId
) : IRequest<GiftCardDetailDto?>;

public sealed record CheckGiftCardBalanceQuery(
    Guid TenantId,
    string Code,
    Guid BranchId
) : IRequest<GiftCardDetailDto?>;

