using System;

namespace OticaSaas.Domain.Entities;

public sealed class ProductFiscalProfile : AuditableEntity
{
    public Guid ProductId { get; set; }

    public string? Ncm { get; set; }
    public string? Cest { get; set; }
    public int? OriginCode { get; set; }
    public string? TaxUnit { get; set; } = "UN";
    public string? CfopSaidaInterna { get; set; }

    public Product? Product { get; set; }
}
