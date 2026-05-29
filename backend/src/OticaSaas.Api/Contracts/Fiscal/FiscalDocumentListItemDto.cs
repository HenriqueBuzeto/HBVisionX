namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class FiscalDocumentListItemDto
{
    public string Id { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public string? AccessKey { get; set; }
    public int? Number { get; set; }
    public int? Series { get; set; }

    public string? SefazStatusCode { get; set; }
    public string? SefazMessage { get; set; }

    public string? SaleId { get; set; }

    public string CreatedAt { get; set; } = string.Empty;
}
