namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class FiscalJobListItemDto
{
    public string Id { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;

    public string FiscalDocumentId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public int Attempts { get; set; }
    public int MaxAttempts { get; set; }
    public string? NextAttemptAt { get; set; }
    public string? ErrorMessage { get; set; }

    public string CreatedAt { get; set; } = string.Empty;
}
