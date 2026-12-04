using MediatR;
using System;

namespace OticaSaas.Application.Modules.GiftCards.Commands;

public sealed class CancelGiftCardCommand : IRequest<Unit>
{
    public Guid TenantId { get; set; }
    public Guid GiftCardId { get; set; }
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Ação administrativa: "BLOCK" (preserva saldo legítimo, bloqueando resgates) ou "CANCEL" (extingue obrigação financeira)
    /// </summary>
    public string ActionType { get; set; } = "BLOCK";

    /// <summary>
    /// Modalidade de resolução em caso de cancelamento com saldo: "REFUND_CASH", "TRANSFERRED_NEW_CARD", "FORFEIT_FRAUD"
    /// </summary>
    public string? SettlementMode { get; set; }

    public string IdempotencyKey { get; set; } = string.Empty;
}

