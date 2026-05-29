namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class FiscalSeriesDto
{
    public string Id { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;
    public int Series { get; set; }
    public int NextNumber { get; set; }
    public string Environment { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
