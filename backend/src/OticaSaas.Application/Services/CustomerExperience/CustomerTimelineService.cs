using System;
using System.Collections.Generic;
using System.Linq;
using OticaSaas.Domain.Entities;

namespace OticaSaas.Application.Services.CustomerExperience;

public sealed class CustomerTimelineService
{
    public string TranslateStatus(string status)
    {
        if (string.IsNullOrWhiteSpace(status)) return "Seu pedido está em processamento.";

        return status.ToLowerInvariant() switch
        {
            "draft" => "Pedido registrado na loja.",
            "awaiting_approval" => "Aguardando confirmação do pagamento.",
            "awaiting_lab" or "sent_to_lab" => "Seu pedido foi enviado ao laboratório de lentes.",
            "in_production" => "Lentes em produção no laboratório.",
            "received_from_lab" or "ready_for_assembly" => "Lentes recebidas, armação em fase de montagem.",
            "assembled" or "quality_check" => "Seu óculos foi montado e está em controle de qualidade.",
            "ready_for_delivery" => "Seu óculos está pronto para retirada na loja! 🎉",
            "delivered" => "Pedido retirado com sucesso. Obrigado pela preferência! 👓",
            "cancelled" => "Pedido cancelado.",
            _ => "Seu pedido está em processamento."
        };
    }

    public List<PublicTimelineEventDto> TranslateTimeline(IEnumerable<OpticalWorkOrderTimeline> timelineEvents)
    {
        if (timelineEvents == null) return new List<PublicTimelineEventDto>();

        return timelineEvents
            .OrderBy(e => e.CreatedAt)
            .Select(e => new PublicTimelineEventDto
            {
                Date = e.CreatedAt,
                Message = TranslateStatus(e.NewStatus ?? e.EventType)
            })
            .ToList();
    }
}

public sealed class PublicTimelineEventDto
{
    public DateTimeOffset Date { get; set; }
    public string Message { get; set; } = string.Empty;
}
