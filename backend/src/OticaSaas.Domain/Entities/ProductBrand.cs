using System;
using System.Collections.Generic;

namespace OticaSaas.Domain.Entities;

public class ProductBrand : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string NormalizedName { get; set; } = string.Empty;

    // Detentor / Fabricante
    public string? ManufacturerName { get; set; }

    // Segmentação de catálogo
    public string? Segment { get; set; }

    // Política Comercial & Pós-Venda (Defaults/Sugestões)
    public Guid? DefaultSupplierId { get; set; }
    public Supplier? DefaultSupplier { get; set; }

    public int? DefaultWarrantyMonths { get; set; }
    public decimal? SuggestedMarkupPercent { get; set; }

    // Representante Comercial
    public string? RepresentativeName { get; set; }
    public string? RepresentativePhone { get; set; }
    public string? RepresentativeEmail { get; set; }

    // Observações internas
    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;

    // Relacionamento 1:N com Fornecedores homologados da Marca
    public ICollection<ProductBrandSupplier> BrandSuppliers { get; set; } = new List<ProductBrandSupplier>();
}
