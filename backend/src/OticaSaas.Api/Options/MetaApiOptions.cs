namespace OticaSaas.Api.Options;

/// <summary>
/// Opções de configuração para API Meta (Facebook WhatsApp).
/// </summary>
public class MetaApiOptions
{
    public const string SectionName = "MetaApi";

    /// <summary>
    /// ID do telefone (Phone Number ID) da Meta.
    /// </summary>
    public string PhoneNumberId { get; set; } = string.Empty;

    /// <summary>
    /// Access token da Meta.
    /// </summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// URL base para envio de mensagens.
    /// </summary>
    public string MessagesUrl { get; set; } = "https://graph.facebook.com/v18.0/{phoneNumberId}/messages";

    /// <summary>
    /// URL base para verificação de telefone.
    /// </summary>
    public string PhoneNumbersUrl { get; set; } = "https://graph.facebook.com/v18.0/{phoneNumberId}/phone_numbers/{phoneNumber}";
}
