namespace OticaSaas.Domain.Entities;

public sealed class CompanyProfile : AuditableEntity
{
    public string Cnpj { get; set; } = string.Empty;
    public string CnpjRoot { get; set; } = string.Empty;

    public string? RazaoSocial { get; set; }
    public string? NomeFantasia { get; set; }

    public string? InscricaoEstadual { get; set; }
    public string? InscricaoMunicipal { get; set; }

    public string? RegimeTributario { get; set; }
    public string? CnaePrincipal { get; set; }

    public string? EmailFiscal { get; set; }
    public string? EmailFinanceiro { get; set; }

    public string? Telefone { get; set; }
    public string? Whatsapp { get; set; }

    public CompanyAddress? Address { get; set; }
    public CompanyLegalResponsible? LegalResponsible { get; set; }

    public Tenant Tenant { get; set; } = null!;
}
