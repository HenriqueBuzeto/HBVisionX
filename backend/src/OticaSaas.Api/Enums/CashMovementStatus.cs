using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de um movimento de caixa.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CashMovementStatus
{
    /// <summary>
    /// Ativo - movimento registrado e válido.
    /// </summary>
    Active
}
