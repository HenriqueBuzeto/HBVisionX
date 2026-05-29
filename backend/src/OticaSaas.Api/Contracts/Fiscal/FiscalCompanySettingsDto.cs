namespace OticaSaas.Api.Contracts.Fiscal;

public sealed class FiscalCompanySettingsDto
{
    public string Id { get; set; } = string.Empty;
    public string BranchId { get; set; } = string.Empty;

    public string Cnpj { get; set; } = string.Empty;
    public string RazaoSocial { get; set; } = string.Empty;
    public string? NomeFantasia { get; set; }
    public string? Ie { get; set; }
    public string? Im { get; set; }

    public string? Crt { get; set; }
    public string? RegimeTributario { get; set; }

    public string Uf { get; set; } = string.Empty;
    public string CidadeCodigoIbge { get; set; } = string.Empty;

    public string AmbienteSefaz { get; set; } = string.Empty;
    public bool EmiteNfe { get; set; }
    public bool EmiteNfce { get; set; }
}
