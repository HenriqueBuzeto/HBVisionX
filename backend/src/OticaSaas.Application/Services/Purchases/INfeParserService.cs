namespace OticaSaas.Application.Services.Purchases
{
    public interface INfeParserService
    {
        ParsedNfe Parse(string xmlContent, NfeImportOptions? options = null);
    }
}
