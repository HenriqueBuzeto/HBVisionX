using System.Text.Json.Serialization;

namespace OticaSaas.Api.Enums;

/// <summary>
/// Status de um documento fiscal (NFC-e).
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum FiscalDocumentStatus
{
    /// <summary>
    /// Pendente - documento aguardando processamento.
    /// </summary>
    Pending,

    /// <summary>
    /// Autorizado - documento autorizado pela SEFAZ.
    /// </summary>
    Authorized,

    /// <summary>
    /// Rejeitado - documento rejeitado pela SEFAZ.
    /// </summary>
    Rejected,

    /// <summary>
    /// Falha - erro ao processar o documento.
    /// </summary>
    Failed,

    /// <summary>
    /// Cancelado - documento cancelado.
    /// </summary>
    Cancelled
}
