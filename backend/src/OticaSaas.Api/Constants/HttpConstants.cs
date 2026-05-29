namespace OticaSaas.Api.Constants;

/// <summary>
/// Constantes relacionadas a configurações HTTP.
/// </summary>
public static class HttpConstants
{
    /// <summary>
    /// Timeout padrão para requisições HTTP externas (em segundos).
    /// </summary>
    public const int DefaultTimeoutSeconds = 30;

    /// <summary>
    /// Clock skew tolerado para validação de tokens JWT (em segundos).
    /// </summary>
    public const int JwtClockSkewSeconds = 30;
}
