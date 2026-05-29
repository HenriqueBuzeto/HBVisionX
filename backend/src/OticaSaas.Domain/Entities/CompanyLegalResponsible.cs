namespace OticaSaas.Domain.Entities;

public sealed class CompanyLegalResponsible : AuditableEntity
{
    public Guid CompanyProfileId { get; set; }

    public string? Nome { get; set; }
    public string? Cpf { get; set; }
    public string? Email { get; set; }
    public string? Telefone { get; set; }
    public string? Cargo { get; set; }

    public CompanyProfile CompanyProfile { get; set; } = null!;
}
