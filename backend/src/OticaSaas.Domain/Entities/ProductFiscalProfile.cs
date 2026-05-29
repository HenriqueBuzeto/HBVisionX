namespace OticaSaas.Domain.Entities;

public sealed class ProductFiscalProfile : AuditableEntity
{
    public Guid ProductId { get; set; }

    public string? Ncm { get; set; }
    public string? CfopSaidaInterna { get; set; }

    public Product? Product { get; set; }
}
