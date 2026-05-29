namespace OticaSaas.Api.Constants;

/// <summary>
/// Mensagens de erro específicas do módulo fiscal.
/// </summary>
public static class FiscalErrorMessages
{
    /// <summary>
    /// Mensagem de erro quando o prazo de cancelamento expirou.
    /// </summary>
    public const string CancellationDeadlineExpired = "Prazo de cancelamento expirado (acima de 24 horas).";

    /// <summary>
    /// Mensagem de erro quando a justificativa é muito curta.
    /// </summary>
    public const string JustificationTooShort = "Justificativa deve ter no mínimo 15 caracteres.";
}
