using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de uma venda.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SaleStatus
{
    /// <summary>
    /// Rascunho - venda em criação, ainda não finalizada.
    /// </summary>
    Draft,

    /// <summary>
    /// Completada - venda finalizada com sucesso.
    /// </summary>
    Completed,

    /// <summary>
    /// Cancelada - venda cancelada.
    /// </summary>
    Cancelled
}
