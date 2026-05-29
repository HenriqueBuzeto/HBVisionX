using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de um alvo de campanha de marketing.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignTargetStatus
{
    /// <summary>
    /// Pendente - aguardando envio.
    /// </summary>
    Pending,

    /// <summary>
    /// Falha - envio falhou.
    /// </summary>
    Failed
}
