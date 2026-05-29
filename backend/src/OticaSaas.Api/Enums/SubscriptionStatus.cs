using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de uma assinatura.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SubscriptionStatus
{
    /// <summary>
    /// Ativo - assinatura em vigor.
    /// </summary>
    Active
}
