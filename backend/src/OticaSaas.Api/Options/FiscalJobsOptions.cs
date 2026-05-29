namespace OticaSaas.Api.Options;

public class FiscalJobsOptions
{
    public const string SectionName = "FiscalJobs";

    /// <summary>
    /// Habilita ou desabilita o FiscalJobWorker.
    /// Útil para desenvolvimento quando não se deseja processar jobs fiscais.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Intervalo em segundos entre tentativas de polling de jobs.
    /// </summary>
    public int PollingIntervalSeconds { get; set; } = 10;
}
