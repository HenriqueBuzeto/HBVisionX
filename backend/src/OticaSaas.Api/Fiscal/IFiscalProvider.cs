namespace OticaSaas.Api.Fiscal;

public sealed record IssueFiscalDocumentResult(
    bool Ok,
    string Status,
    string Message,
    string? AccessKey,
    string? Protocol,
    string? SefazStatusCode,
    string? SefazMessage,
    string? XmlAuthorized,
    byte[]? DanfePdf);

public interface IFiscalProvider
{
    Task<IssueFiscalDocumentResult> IssueNfceAsync(Guid fiscalDocumentId, CancellationToken cancellationToken);
}
