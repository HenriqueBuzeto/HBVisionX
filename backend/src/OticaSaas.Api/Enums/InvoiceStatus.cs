using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de uma fatura de assinatura.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum InvoiceStatus
{
    /// <summary>
    /// Aberto - fatura pendente de pagamento.
    /// </summary>
    Open
}
