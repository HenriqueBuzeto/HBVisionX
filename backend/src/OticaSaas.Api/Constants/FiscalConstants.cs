namespace OticaSaas.Api.Constants;

/// <summary>
/// Constantes relacionadas a operações fiscais.
/// </summary>
public static class FiscalConstants
{
    /// <summary>
    /// Prazo máximo (em horas) para cancelamento de NFC-e após autorização.
    /// </summary>
    public const int CancellationDeadlineHours = 24;

    /// <summary>
    /// Delay (em segundos) entre tentativas de reenvio de documentos fiscais.
    /// </summary>
    public const int RetryDelaySeconds = 10;

    /// <summary>
    /// Tamanho mínimo (em caracteres) da justificativa de cancelamento.
    /// </summary>
    public const int CancellationJustificationMinLength = 15;
}
