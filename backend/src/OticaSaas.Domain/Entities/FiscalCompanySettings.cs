namespace OticaSaas.Domain.Entities;

public sealed class FiscalCompanySettings : AuditableEntity
{
    public Guid BranchId { get; set; }

    public string Cnpj { get; set; } = string.Empty;
    public string RazaoSocial { get; set; } = string.Empty;
    public string? NomeFantasia { get; set; }
    public string? Ie { get; set; }
    public string? Im { get; set; }

    public string? Crt { get; set; }
    public string? RegimeTributario { get; set; }

    public string Uf { get; set; } = string.Empty;
    public string CidadeCodigoIbge { get; set; } = string.Empty;

    public string? CscToken { get; set; }
    public string? CscId { get; set; }

    public string AmbienteSefaz { get; set; } = "homologation";
    public bool EmiteNfe { get; set; }
    public bool EmiteNfce { get; set; }

    public Branch? Branch { get; set; }
}
