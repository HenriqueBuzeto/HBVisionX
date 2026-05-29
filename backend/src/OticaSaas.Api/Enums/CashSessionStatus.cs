using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de uma sessão de caixa.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CashSessionStatus
{
    /// <summary>
    /// Aberto - caixa em uso.
    /// </summary>
    Open,

    /// <summary>
    /// Fechado - caixa encerrado.
    /// </summary>
    Closed
}
