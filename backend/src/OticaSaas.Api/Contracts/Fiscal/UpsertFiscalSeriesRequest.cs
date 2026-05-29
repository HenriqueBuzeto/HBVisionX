namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class UpsertFiscalSeriesRequest
{
    public Guid BranchId { get; set; }

    public string Model { get; set; } = "65";
    public int Series { get; set; }
    public int NextNumber { get; set; } = 1;
    public string Environment { get; set; } = "homologation";
    public string Status { get; set; } = "active";
}
