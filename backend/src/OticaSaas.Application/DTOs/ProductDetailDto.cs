using System;
using System.Collections.Generic;

namespace OticaSaas.Application.DTOs;

public sealed record ProductDetailDto(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    Guid? BrandId,
    string? BrandName,
    Guid? ModelId,
    string? ModelName,
    Guid? CategoryId,
    string? CategoryName,
    Guid? CollectionId,
    string? CollectionName,
    string Status,
    decimal Price,
    decimal? Cost,
    bool StockControl,
    string ProductType,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    ProductFrameDetailDto? Frame,
    ProductLensDetailDto? Lens,
    IReadOnlyList<ProductBarcodeItemDto> Barcodes,
    ProductFiscalProfileDetailDto? FiscalProfile,
    IReadOnlyList<ProductSupplierItemDto> Suppliers,
    IReadOnlyList<ProductBranchStockSummaryDto> StockBalances,
    decimal TotalStockQuantity,
    decimal TotalReservedQuantity,
    decimal TotalAvailableQuantity,
    // Modelos Canônicos Estruturados para o Frontend Enterprise (Item 32)
    ProductBrandLookupDto? Brand = null,
    ProductModelLookupDto? Model = null,
    ProductCategoryLookupDto? Category = null,
    ProductCollectionLookupDto? Collection = null
);

public sealed record ProductFrameDetailDto(
    string? Model,
    string? Color,
    string? Material,
    string? Gender,
    string? Shape,
    decimal? EyeSize,
    decimal? Bridge,
    decimal? Temple,
    decimal? MeasureB,
    decimal? Ed,
    string? RimType,
    string? ManufacturerCode,
    string? InternalCode,
    // Canônicos Master Data
    Guid? ShapeId = null,
    string? ShapeName = null,
    Guid? GenderId = null,
    string? GenderName = null,
    Guid? MountTypeId = null,
    string? MountTypeName = null,
    Guid? PrimaryColorId = null,
    string? PrimaryColorName = null,
    IReadOnlyList<FrameMaterialDto>? Materials = null
);

public sealed record ProductLensDetailDto(
    string? Manufacturer,
    string? Line,
    string? LensType,
    decimal? Index,
    string? Material,
    string? FocalType,
    bool BlueLight,
    bool Photosensitive,
    bool Polarized,
    bool AntiReflective,
    int? WarrantyMonths,
    // Canônicos Master Data
    Guid? ManufacturerId = null,
    string? ManufacturerName = null,
    Guid? LineId = null,
    string? LineName = null,
    Guid? DesignId = null,
    string? DesignName = null,
    Guid? MaterialId = null,
    string? MaterialName = null,
    Guid? RefractiveIndexId = null,
    decimal? RefractiveIndexValue = null,
    string? RefractiveIndexLabel = null,
    IReadOnlyList<LensTreatmentDto>? Treatments = null
);

public sealed record ProductBarcodeItemDto(
    Guid Id,
    string Barcode,
    string Type,
    bool IsPrimary
);

public sealed record ProductFiscalProfileDetailDto(
    Guid Id,
    string? Ncm,
    string? Cest,
    int? OriginCode,
    string? TaxUnit,
    string? CfopSaidaInterna
);

public sealed record ProductSupplierItemDto(
    Guid Id,
    Guid SupplierId,
    string SupplierName,
    string? SupplierCnpj,
    string? SupplierProductCode,
    string? SupplierReference,
    decimal? LastCost,
    int? LeadTimeDays,
    bool IsPreferred,
    string? Notes
);

public sealed record ProductBranchStockSummaryDto(
    Guid BranchId,
    string BranchName,
    decimal PhysicalQuantity,
    decimal ReservedQuantity,
    decimal AvailableQuantity,
    decimal? MinStock,
    decimal? MaxStock,
    string? Location
);

public sealed record UpdateProductDetailRequest(
    string Sku,
    string Name,
    string? Description,
    Guid? BrandId,
    Guid? ModelId,
    Guid? CategoryId,
    Guid? CollectionId,
    string Status,
    decimal Price,
    decimal? Cost,
    bool StockControl,
    string ProductType,
    int Version,
    UpdateProductFrameRequest? Frame,
    UpdateProductLensRequest? Lens,
    IReadOnlyList<UpdateProductBarcodeRequest>? Barcodes,
    UpdateProductFiscalProfileRequest? FiscalProfile,
    IReadOnlyList<UpdateProductSupplierRequest>? Suppliers
);

public sealed record UpdateProductFrameRequest(
    string? Model,
    string? Color,
    string? Material,
    string? Gender,
    string? Shape,
    decimal? EyeSize,
    decimal? Bridge,
    decimal? Temple,
    decimal? MeasureB,
    decimal? Ed,
    string? RimType,
    string? ManufacturerCode,
    string? InternalCode,
    // Canônicos Master Data
    Guid? ShapeId = null,
    Guid? GenderId = null,
    Guid? MountTypeId = null,
    Guid? PrimaryColorId = null,
    IReadOnlyList<Guid>? MaterialIds = null
);

public sealed record UpdateProductLensRequest(
    string? Manufacturer,
    string? Line,
    string? LensType,
    decimal? Index,
    string? Material,
    string? FocalType,
    bool BlueLight,
    bool Photosensitive,
    bool Polarized,
    bool AntiReflective,
    int? WarrantyMonths,
    // Canônicos Master Data
    Guid? ManufacturerId = null,
    Guid? LineId = null,
    Guid? DesignId = null,
    Guid? MaterialId = null,
    Guid? RefractiveIndexId = null,
    IReadOnlyList<Guid>? TreatmentIds = null
);

public sealed record UpdateProductBarcodeRequest(
    Guid? Id,
    string Barcode,
    string? Type,
    bool IsPrimary
);

public sealed record UpdateProductFiscalProfileRequest(
    string? Ncm,
    string? Cest,
    int? OriginCode,
    string? TaxUnit,
    string? CfopSaidaInterna
);

public sealed record UpdateProductSupplierRequest(
    Guid? Id,
    Guid SupplierId,
    string? SupplierProductCode,
    string? SupplierReference,
    decimal? LastCost,
    int? LeadTimeDays,
    bool IsPreferred,
    string? Notes
);

public sealed record UpdateProductGeneralRequest(
    string? Sku,
    string Name,
    string? Description,
    Guid? BrandId,
    Guid? ModelId,
    Guid? CategoryId,
    Guid? CollectionId,
    string? Status,
    bool StockControl,
    string? ProductType,
    int Version
);

public sealed record UpdateProductOpticalSpecificationRequest(
    string ProductType,
    int Version,
    UpdateProductFrameRequest? Frame,
    UpdateProductLensRequest? Lens
);

public sealed record UpdateProductCommercialRequest(
    decimal Price,
    decimal? Cost,
    int Version
);

public sealed record UpdateProductFiscalRequest(
    string? Ncm,
    string? Cest,
    int? OriginCode,
    string? TaxUnit,
    string? CfopSaidaInterna,
    int Version
);

public sealed record AddProductBarcodeRequest(
    string Barcode,
    string? Type,
    bool IsPrimary
);

public sealed record AddProductSupplierRequest(
    Guid SupplierId,
    string? SupplierProductCode,
    string? SupplierReference,
    decimal? LastCost,
    int? LeadTimeDays,
    bool IsPreferred,
    string? Notes
);
