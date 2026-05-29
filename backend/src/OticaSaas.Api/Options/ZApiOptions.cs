namespace OticaSaas.Api.Options;

/// <summary>
/// Opções de configuração para API Z-API (WhatsApp).
/// </summary>
public class ZApiOptions
{
    public const string SectionName = "ZApi";

    /// <summary>
    /// ID da instância Z-API.
    /// </summary>
    public string InstanceId { get; set; } = string.Empty;

    /// <summary>
    /// API key da Z-API.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// URL base para envio de mensagens.
    /// </summary>
    public string SendTextUrl { get; set; } = "https://api.z-api.io/instances/{instanceId}/token/{apiKey}/send-text";

    /// <summary>
    /// URL base para verificação de telefone.
    /// </summary>
    public string PhoneExistsUrl { get; set; } = "https://api.z-api.io/instances/{instanceId}/token/{apiKey}/phone-exists/{phoneNumber}";
}
