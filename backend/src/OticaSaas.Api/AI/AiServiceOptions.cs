namespace OticaSaas.Api.AI;

public sealed class AiServiceOptions
{
    public const string SectionName = "AI";

    public string ServiceUrl { get; set; } = "http://localhost:8001";
    public string ApiKey { get; set; } = "internal-api-key";
}
