using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de uma comissão.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CommissionStatus
{
    /// <summary>
    /// Pendente - comissão aguardando pagamento.
    /// </summary>
    Pending,

    /// <summary>
    /// Bloqueado - comissão bloqueada.
    /// </summary>
    Blocked
}
