namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class IssueNfceFromSaleResponse
{
    public string FiscalDocumentId { get; set; } = string.Empty;
    public string FiscalJobId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
