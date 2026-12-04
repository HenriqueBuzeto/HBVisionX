using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs;

#region Lookups Compactos

public sealed record MasterDataLookupDto(
    Guid Id,
    string Label,
    string? Code = null,
    bool IsActive = true,
    int Version = 1
);

#endregion

#region Brands (Marcas)

public sealed record BrandSupplierItemDto(
    Guid Id,
    Guid SupplierId,
    string SupplierName,
    bool IsDefault,
    bool IsActive,
    string? Notes
);

public sealed record ProductBrandLookupDto(
    Guid Id,
    string Name,
    string? Code,
    Guid? DefaultSupplierId = null,
    string? DefaultSupplierName = null,
    string? Segment = null,
    int? DefaultWarrantyMonths = null,
    decimal? SuggestedMarkupPercent = null,
    bool IsActive = true,
    int Version = 1
);

public sealed record ProductBrandAdminDto(
    Guid Id,
    string Name,
    string? Code,
    string NormalizedName,
    string? ManufacturerName,
    string? Segment,
    Guid? DefaultSupplierId,
    string? DefaultSupplierName,
    int? DefaultWarrantyMonths,
    decimal? SuggestedMarkupPercent,
    string? RepresentativeName,
    string? RepresentativePhone,
    string? RepresentativeEmail,
    string? Notes,
    bool IsActive,
    int Version,
    int UsageCount,
    List<BrandSupplierItemDto> Suppliers,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public sealed record BrandSupplierInputRequest(
    Guid SupplierId,
    bool IsDefault,
    bool IsActive,
    string? Notes
);

public sealed record CreateProductBrandRequest(
    string Name,
    string? Code,
    string? ManufacturerName = null,
    string? Segment = null,
    Guid? DefaultSupplierId = null,
    int? DefaultWarrantyMonths = null,
    decimal? SuggestedMarkupPercent = null,
    string? RepresentativeName = null,
    string? RepresentativePhone = null,
    string? RepresentativeEmail = null,
    string? Notes = null,
    List<BrandSupplierInputRequest>? Suppliers = null
);

public sealed record UpdateProductBrandRequest(
    string Name,
    string? Code,
    string? ManufacturerName = null,
    string? Segment = null,
    Guid? DefaultSupplierId = null,
    int? DefaultWarrantyMonths = null,
    decimal? SuggestedMarkupPercent = null,
    string? RepresentativeName = null,
    string? RepresentativePhone = null,
    string? RepresentativeEmail = null,
    string? Notes = null,
    bool IsActive = true,
    int Version = 1,
    List<BrandSupplierInputRequest>? Suppliers = null
);

#endregion

#region Models (Modelos)

public sealed record ProductModelLookupDto(
    Guid Id,
    Guid BrandId,
    string Name,
    string Code,
    bool IsActive,
    int Version
);

public sealed record ProductModelAdminDto(
    Guid Id,
    Guid BrandId,
    string BrandName,
    string Name,
    string Code,
    string NormalizedCode,
    string? Description,
    bool IsActive,
    int Version,
    int UsageCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public sealed record CreateProductModelRequest(
    Guid BrandId,
    string Name,
    string Code,
    string? Description
);

public sealed record UpdateProductModelRequest(
    string Name,
    string Code,
    string? Description,
    bool IsActive,
    int Version
);

#endregion

#region Categories / Taxonomy (Taxonomia)

public sealed record ProductCategoryLookupDto(
    Guid Id,
    string Name,
    string? Code,
    string NodeType,
    Guid? ParentId,
    bool IsActive,
    int Version
);

public sealed record ProductCategoryNodeDto(
    Guid Id,
    string Name,
    string? Code,
    string NodeType,
    Guid? ParentId,
    int SortOrder,
    bool IsActive,
    int Version,
    int UsageCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ProductCategoryNodeDto> Children
);

public sealed record CreateProductCategoryRequest(
    string Name,
    string? Code,
    string NodeType, // GROUP, CATEGORY, SUBGROUP
    Guid? ParentId,
    int SortOrder = 0
);

public sealed record UpdateProductCategoryRequest(
    string Name,
    string? Code,
    int SortOrder,
    bool IsActive,
    int Version
);

#endregion

#region Collections (Coleções)

public sealed record ProductCollectionLookupDto(
    Guid Id,
    string Name
);

public sealed record ProductCollectionAdminDto(
    Guid Id,
    string Name,
    int UsageCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt
);

public sealed record CreateProductCollectionRequest(
    string Name
);

public sealed record UpdateProductCollectionRequest(
    string Name
);

#endregion

#region Frame Attributes (Atributos de Armação)

public sealed record FrameMaterialDto(
    Guid Id,
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record CreateFrameMaterialRequest(
    string Name,
    string? Code
);

public sealed record UpdateFrameMaterialRequest(
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record CatalogColorDto(
    Guid Id,
    string Name,
    string? HexCode,
    bool IsActive,
    int Version
);

public sealed record CreateCatalogColorRequest(
    string Name,
    string? HexCode
);

public sealed record UpdateCatalogColorRequest(
    string Name,
    string? HexCode,
    bool IsActive,
    int Version
);

public sealed record FrameShapeDto(
    Guid Id,
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record CreateFrameShapeRequest(
    string Name,
    string? Code
);

public sealed record UpdateFrameShapeRequest(
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record CatalogGenderDto(
    Guid Id,
    string Name,
    string Code,
    bool IsActive,
    int Version
);

public sealed record CreateCatalogGenderRequest(
    string Name,
    string Code
);

public sealed record UpdateCatalogGenderRequest(
    string Name,
    string Code,
    bool IsActive,
    int Version
);

public sealed record FrameMountTypeDto(
    Guid Id,
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record CreateFrameMountTypeRequest(
    string Name,
    string? Code
);

public sealed record UpdateFrameMountTypeRequest(
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

#endregion

#region Lens Catalog (Catálogo de Lentes)

public sealed record LensManufacturerDto(
    Guid Id,
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record CreateLensManufacturerRequest(
    string Name,
    string? Code
);

public sealed record UpdateLensManufacturerRequest(
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record LensLineDto(
    Guid Id,
    Guid ManufacturerId,
    string ManufacturerName,
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record CreateLensLineRequest(
    Guid ManufacturerId,
    string Name,
    string? Code
);

public sealed record UpdateLensLineRequest(
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record LensDesignDto(
    Guid Id,
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record CreateLensDesignRequest(
    string Name,
    string? Code
);

public sealed record UpdateLensDesignRequest(
    string Name,
    string? Code,
    bool IsActive,
    int Version
);

public sealed record LensMaterialDto(
    Guid Id,
    string Name,
    decimal? DefaultIndex,
    decimal? AbbeValue,
    bool IsActive,
    int Version
);

public sealed record CreateLensMaterialRequest(
    string Name,
    decimal? DefaultIndex,
    decimal? AbbeValue
);

public sealed record UpdateLensMaterialRequest(
    string Name,
    decimal? DefaultIndex,
    decimal? AbbeValue,
    bool IsActive,
    int Version
);

public sealed record LensRefractiveIndexDto(
    Guid Id,
    decimal Value,
    string Label,
    int SortOrder,
    bool IsActive,
    int Version
);

public sealed record CreateLensRefractiveIndexRequest(
    decimal Value,
    string Label,
    int SortOrder = 0
);

public sealed record UpdateLensRefractiveIndexRequest(
    decimal Value,
    string Label,
    int SortOrder,
    bool IsActive,
    int Version
);

public sealed record LensTreatmentDto(
    Guid Id,
    string Name,
    string Category,
    bool IsActive,
    int Version
);

public sealed record CreateLensTreatmentRequest(
    string Name,
    string Category
);

public sealed record UpdateLensTreatmentRequest(
    string Name,
    string Category,
    bool IsActive,
    int Version
);

#endregion
