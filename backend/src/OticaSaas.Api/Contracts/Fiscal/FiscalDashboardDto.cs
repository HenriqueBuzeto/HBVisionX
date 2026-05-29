namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class FiscalDashboardDto
{
    public int DocumentsPending { get; set; }
    public int DocumentsFailed { get; set; }
    public int JobsPending { get; set; }
    public int JobsFailed { get; set; }

    public int PendingProductsMissingNcm { get; set; }
    public int PendingProductsMissingCfop { get; set; }
    public int PendingMissingCertificate { get; set; }
    public int PendingMissingSeries { get; set; }
}
