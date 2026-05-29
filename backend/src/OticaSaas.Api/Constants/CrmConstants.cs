namespace OticaSaas.Api.Constants;

/// <summary>
/// Constantes relacionadas ao CRM.
/// </summary>
public static class CrmConstants
{
    /// <summary>
    /// Intervalo (em segundos) entre polls de automações CRM.
    /// </summary>
    public const int AutomationPollIntervalSeconds = 30;

    /// <summary>
    /// Tamanho máximo do código de cliente (em caracteres).
    /// </summary>
    public const int CustomerCodeMaxLength = 8;
}
