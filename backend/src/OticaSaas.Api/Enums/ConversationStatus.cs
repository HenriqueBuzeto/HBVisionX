using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de uma conversa (WhatsApp, etc).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ConversationStatus
{
    /// <summary>
    /// Aberto - conversa em andamento.
    /// </summary>
    Open,

    /// <summary>
    /// Fechado - conversa encerrada.
    /// </summary>
    Closed
}
