using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de uma campanha de marketing.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CampaignStatus
{
    /// <summary>
    /// Rascunho - campanha em criação.
    /// </summary>
    Draft,

    /// <summary>
    /// Ativo - campanha em execução.
    /// </summary>
    Active,

    /// <summary>
    /// Completado - campanha concluída.
    /// </summary>
    Completed
}
