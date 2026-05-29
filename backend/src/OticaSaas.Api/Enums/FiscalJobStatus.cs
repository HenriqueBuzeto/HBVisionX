using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de um job fiscal.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FiscalJobStatus
{
    /// <summary>
    /// Pendente - job aguardando processamento.
    /// </summary>
    Pending,

    /// <summary>
    /// Processando - job em execução.
    /// </summary>
    Processing,

    /// <summary>
    /// Falha - job falhou permanentemente.
    /// </summary>
    Failed,

    /// <summary>
    /// Retentativa - job aguardando nova tentativa.
    /// </summary>
    Retrying
}
