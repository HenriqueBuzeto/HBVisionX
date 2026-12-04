using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Attributes;
using OticaSaas.Api.Security;
using OticaSaas.Api.Services;
using OticaSaas.Application.DTOs;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Application.Validation;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/catalog")]
public sealed class CatalogController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditLogService _audit;

    public CatalogController(AppDbContext db, AuditLogService audit)
    {
        _db = db;
        _audit = audit;
    }

    [HttpGet("products")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> GetProducts([FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.Products
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(search) || (p.Sku != null && p.Sku.ToLower().Contains(search)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var productIds = items.Select(p => p.Id).ToList();
        var stockBalances = await _db.StockBalances
            .AsNoTracking()
            .Where(sb => sb.TenantId == tenantId && productIds.Contains(sb.ProductId))
            .ToListAsync(cancellationToken);

        var canViewCost = User.HasClaim("permission", Permissions.Sales.CostView) ||
                          User.HasClaim("permission", Permissions.Pricing.Manage);

        var resultItems = items.Select(p => {
            var stock = stockBalances.FirstOrDefault(sb => sb.ProductId == p.Id)?.PhysicalQuantity ?? 0;
            return new {
                p.Id,
                p.TenantId,
                p.Sku,
                p.Name,
                p.Description,
                p.BrandId,
                p.CategoryId,
                p.CollectionId,
                p.Status,
                p.Price,
                Cost = canViewCost ? p.Cost : null,
                p.StockControl,
                p.TaxProfile,
                p.Attributes,
                p.ProductType,
                p.CreatedAt,
                Stock = stock
            };
        }).ToList();

        return Ok(new { items = resultItems, totalCount, page, pageSize });
    }

    [HttpGet("products/{id:guid}")]
    [HttpGet("products/{id:guid}/details")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> GetProductById(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        Product? product = await _db.Products
            .AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.Model)
            .Include(p => p.Category)
            .Include(p => p.Collection)
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (product == null)
        {
            return NotFound(new { message = "Produto não encontrado" });
        }

        string? brandName = product.Brand?.Name;
        string? modelName = product.Model != null ? $"{product.Model.Code} - {product.Model.Name}" : null;
        string? categoryName = product.Category?.Name;
        string? collectionName = product.Collection?.Name;

        ProductFrameDetailDto? frameDto = null;
        var frame = await _db.Frames
            .AsNoTracking()
            .Include(f => f.ShapeEntity)
            .Include(f => f.GenderEntity)
            .Include(f => f.MountType)
            .Include(f => f.PrimaryColor)
            .Include(f => f.MaterialAssignments).ThenInclude(a => a.Material)
            .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.ProductId == id, cancellationToken);

        if (frame != null)
        {
            var materialsList = frame.MaterialAssignments
                .Where(a => a.Material != null)
                .Select(a => new FrameMaterialDto(a.Material!.Id, a.Material.Name, a.Material.Code, a.Material.IsActive, a.Material.Version))
                .ToList();

            frameDto = new ProductFrameDetailDto(
                frame.Model,
                frame.Color,
                frame.Material,
                frame.Gender,
                frame.Shape,
                frame.EyeSize,
                frame.Bridge,
                frame.Temple,
                frame.MeasureB,
                frame.Ed,
                null,
                frame.ManufacturerCode,
                frame.InternalCode,
                frame.ShapeId,
                frame.ShapeEntity?.Name ?? frame.Shape,
                frame.GenderId,
                frame.GenderEntity?.Name ?? frame.Gender,
                frame.MountTypeId,
                frame.MountType?.Name,
                frame.PrimaryColorId,
                frame.PrimaryColor?.Name ?? frame.Color,
                materialsList
            );
        }

        ProductLensDetailDto? lensDto = null;
        var lens = await _db.Lenses
            .AsNoTracking()
            .Include(l => l.ManufacturerEntity)
            .Include(l => l.LineEntity)
            .Include(l => l.DesignEntity)
            .Include(l => l.MaterialEntity)
            .Include(l => l.RefractiveIndex)
            .Include(l => l.TreatmentAssignments).ThenInclude(a => a.Treatment)
            .FirstOrDefaultAsync(l => l.TenantId == tenantId && l.ProductId == id, cancellationToken);

        if (lens != null)
        {
            var treatmentsList = lens.TreatmentAssignments
                .Where(a => a.Treatment != null)
                .Select(a => new LensTreatmentDto(a.Treatment!.Id, a.Treatment.Name, a.Treatment.Category, a.Treatment.IsActive, a.Treatment.Version))
                .ToList();

            lensDto = new ProductLensDetailDto(
                lens.Manufacturer,
                lens.Line,
                lens.LensType,
                lens.Index,
                lens.Material,
                null,
                lens.BlueLight,
                lens.Photosensitive,
                lens.Polarized,
                lens.AntiReflective,
                lens.WarrantyMonths,
                lens.ManufacturerId,
                lens.ManufacturerEntity?.Name ?? lens.Manufacturer,
                lens.LineId,
                lens.LineEntity?.Name ?? lens.Line,
                lens.DesignId,
                lens.DesignEntity?.Name,
                lens.MaterialId,
                lens.MaterialEntity?.Name ?? lens.Material,
                lens.RefractiveIndexId,
                lens.RefractiveIndex?.Value ?? lens.Index,
                lens.RefractiveIndex?.Label,
                treatmentsList
            );
        }

        var barcodes = await _db.ProductBarcodes
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.ProductId == id && b.DeletedAt == null)
            .OrderByDescending(b => b.IsPrimary)
            .ThenBy(b => b.CreatedAt)
            .Select(b => new ProductBarcodeItemDto(b.Id, b.Barcode, b.Type, b.IsPrimary))
            .ToListAsync(cancellationToken);

        ProductFiscalProfileDetailDto? fiscalDto = null;
        var fiscal = await _db.ProductFiscalProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.ProductId == id, cancellationToken);
        if (fiscal != null)
        {
            fiscalDto = new ProductFiscalProfileDetailDto(
                fiscal.Id,
                fiscal.Ncm,
                fiscal.Cest,
                fiscal.OriginCode,
                fiscal.TaxUnit ?? "UN",
                fiscal.CfopSaidaInterna
            );
        }

        var canViewCost = User.HasClaim("permission", Permissions.Sales.CostView) ||
                          User.HasClaim("permission", Permissions.Pricing.Manage);

        var canViewStockCost = User.HasClaim("permission", Permissions.Stock.CostView);

        var productSuppliers = await _db.ProductSuppliers
            .AsNoTracking()
            .Include(ps => ps.Supplier)
            .Where(ps => ps.TenantId == tenantId && ps.ProductId == id && ps.DeletedAt == null)
            .OrderByDescending(ps => ps.IsPreferred)
            .ThenBy(ps => ps.Supplier.Name)
            .Select(ps => new ProductSupplierItemDto(
                ps.Id,
                ps.SupplierId,
                ps.Supplier.Name,
                ps.Supplier.Document,
                ps.SupplierProductCode,
                ps.SupplierReference,
                canViewCost ? ps.LastCost : null,
                ps.LeadTimeDays,
                ps.IsPreferred,
                ps.Notes
            ))
            .ToListAsync(cancellationToken);

        var branches = await _db.Branches
            .AsNoTracking()
            .Where(b => b.TenantId == tenantId && b.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var stockBalancesRaw = await _db.StockBalances
            .AsNoTracking()
            .Where(sb => sb.TenantId == tenantId && sb.ProductId == id && sb.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var stockBalanceDtos = new List<ProductBranchStockSummaryDto>();
        decimal totalPhysical = 0;
        decimal totalReserved = 0;
        decimal totalAvailable = 0;

        foreach (var branch in branches)
        {
            var bal = stockBalancesRaw.FirstOrDefault(s => s.BranchId == branch.Id);
            var phys = bal?.PhysicalQuantity ?? 0m;
            var res = bal?.ReservedQuantity ?? 0m;
            var avail = bal?.AvailableQuantity ?? (phys - res);

            totalPhysical += phys;
            totalReserved += res;
            totalAvailable += avail;

            stockBalanceDtos.Add(new ProductBranchStockSummaryDto(
                branch.Id,
                branch.Name,
                phys,
                res,
                avail,
                null,
                null,
                null
            ));
        }

        var brandLookup = product.Brand != null ? new ProductBrandLookupDto(
            product.Brand.Id,
            product.Brand.Name,
            product.Brand.Code,
            product.Brand.DefaultSupplierId,
            product.Brand.DefaultSupplier?.Name,
            product.Brand.Segment,
            product.Brand.DefaultWarrantyMonths,
            product.Brand.SuggestedMarkupPercent,
            product.Brand.IsActive,
            product.Brand.Version
        ) : null;
        var modelLookup = product.Model != null ? new ProductModelLookupDto(product.Model.Id, product.Model.BrandId, product.Model.Name, product.Model.Code, product.Model.IsActive, product.Model.Version) : null;
        var categoryLookup = product.Category != null ? new ProductCategoryLookupDto(product.Category.Id, product.Category.Name, product.Category.Code, product.Category.NodeType, product.Category.ParentId, product.Category.IsActive, product.Category.Version) : null;
        var collectionLookup = product.Collection != null ? new ProductCollectionLookupDto(product.Collection.Id, product.Collection.Name) : null;

        var detail = new ProductDetailDto(
            product.Id,
            product.Sku ?? string.Empty,
            product.Name,
            product.Description,
            product.BrandId,
            brandName,
            product.ModelId,
            modelName,
            product.CategoryId,
            categoryName,
            product.CollectionId,
            collectionName,
            product.Status,
            product.Price ?? 0m,
            canViewCost ? product.Cost : null,
            product.StockControl,
            product.ProductType,
            product.Version,
            product.CreatedAt,
            product.UpdatedAt,
            frameDto,
            lensDto,
            barcodes,
            fiscalDto,
            productSuppliers,
            stockBalanceDtos,
            totalPhysical,
            totalReserved,
            totalAvailable,
            brandLookup,
            modelLookup,
            categoryLookup,
            collectionLookup
        );

        return Ok(detail);
    }

    [HttpPost("products")]
    [RequirePermission(Permissions.Products.Create)]
    public async Task<IActionResult> CreateProduct([FromBody] ProductUpsertDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Sku = dto.Sku,
            Name = dto.Name,
            Description = dto.Description,
            BrandId = dto.BrandId,
            CategoryId = dto.CategoryId,
            CollectionId = dto.CollectionId,
            Status = dto.Status ?? "active",
            Price = dto.Price,
            Cost = dto.Cost,
            StockControl = dto.StockControl,
            TaxProfile = dto.TaxProfile,
            Attributes = dto.Attributes,
            ProductType = string.IsNullOrWhiteSpace(dto.ProductType) ? "frame" : dto.ProductType,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.created", "Product", product.Id, userId, null,
            after: new { product.Id, product.Name, product.Sku, product.Price }, cancellationToken: cancellationToken);

        return CreatedAtAction(nameof(GetProductById), new { id = product.Id }, product);
    }

    [HttpPut("products/{id:guid}")]
    [RequirePermission(Permissions.Products.Edit)]
    public async Task<IActionResult> UpdateProduct(Guid id, [FromBody] UpdateProductDetailRequest dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (product == null)
        {
            return NotFound(new { message = "Produto não encontrado" });
        }

        // Optimistic Concurrency Control (OCC)
        if (dto.Version != 0 && product.Version != dto.Version)
        {
            return Conflict(new {
                message = "O produto foi modificado por outro usuário. Recarregue a página para obter os dados mais recentes.",
                currentVersion = product.Version,
                providedVersion = dto.Version
            });
        }

        // Validar Barcodes (GTIN GS1 check digit)
        if (dto.Barcodes != null)
        {
            foreach (var b in dto.Barcodes)
            {
                if (!string.IsNullOrWhiteSpace(b.Barcode) && !GtinValidator.IsValid(b.Barcode, out _, out var gtinError))
                {
                    return BadRequest(new { message = $"Código de barras inválido: {b.Barcode}. {gtinError}" });
                }
            }
        }

        var valGeneral = await MasterDataValidator.ValidateProductGeneralAsync(
            _db, tenantId, dto.BrandId, dto.ModelId, dto.CategoryId, dto.CollectionId, product, cancellationToken);
        if (!valGeneral.IsSuccess)
        {
            var code = valGeneral.Error?.Contains("MODEL_DOES_NOT_BELONG_TO_BRAND") == true
                ? "MODEL_DOES_NOT_BELONG_TO_BRAND"
                : (valGeneral.Error?.Contains("INVALID_TAXONOMY_PARENT") == true ? "INVALID_TAXONOMY_PARENT" : "VALIDATION_ERROR");
            return UnprocessableEntity(new { code = code, message = valGeneral.Error });
        }

        if (dto.Frame != null)
        {
            var currentFrame = await _db.Frames.AsNoTracking().FirstOrDefaultAsync(f => f.TenantId == tenantId && f.ProductId == id, cancellationToken);
            var currentMaterialIds = await _db.FrameMaterialAssignments.AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.FrameId == id)
                .Select(a => a.MaterialId)
                .ToListAsync(cancellationToken);

            var frameVal = await MasterDataValidator.ValidateOpticalFrameAsync(
                _db, tenantId, dto.Frame.ShapeId, dto.Frame.GenderId, dto.Frame.MountTypeId, dto.Frame.PrimaryColorId, dto.Frame.MaterialIds, currentFrame, currentMaterialIds, cancellationToken);
            if (!frameVal.IsSuccess)
                return UnprocessableEntity(new { code = "VALIDATION_ERROR", message = frameVal.Error });
        }

        if (dto.Lens != null)
        {
            var currentLens = await _db.Lenses.AsNoTracking().FirstOrDefaultAsync(l => l.TenantId == tenantId && l.ProductId == id, cancellationToken);
            var currentTreatmentIds = await _db.LensTreatmentAssignments.AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.LensId == id)
                .Select(a => a.TreatmentId)
                .ToListAsync(cancellationToken);

            var lensVal = await MasterDataValidator.ValidateOpticalLensAsync(
                _db, tenantId, dto.Lens.ManufacturerId, dto.Lens.LineId, dto.Lens.DesignId, dto.Lens.MaterialId, dto.Lens.RefractiveIndexId, dto.Lens.TreatmentIds, currentLens, currentTreatmentIds, cancellationToken);
            if (!lensVal.IsSuccess)
            {
                var code = lensVal.Error?.Contains("LENS_LINE_DOES_NOT_BELONG_TO_MANUFACTURER") == true
                    ? "LENS_LINE_DOES_NOT_BELONG_TO_MANUFACTURER"
                    : "VALIDATION_ERROR";
                return UnprocessableEntity(new { code = code, message = lensVal.Error });
            }
        }

        var before = new { product.Name, product.Sku, product.Price, product.Status, product.Version };

        product.Name = dto.Name;
        product.Sku = dto.Sku;
        product.Description = dto.Description;
        product.BrandId = dto.BrandId;
        product.ModelId = dto.ModelId;
        product.CategoryId = dto.CategoryId;
        product.CollectionId = dto.CollectionId;
        product.Status = dto.Status ?? "active";
        product.Price = dto.Price;
        product.Cost = dto.Cost;
        product.StockControl = dto.StockControl;
        if (!string.IsNullOrWhiteSpace(dto.ProductType))
            product.ProductType = dto.ProductType;

        product.Version += 1;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        product.UpdatedBy = userId;

        // Atualizar Frame se aplicável
        if (dto.Frame != null)
        {
            var frame = await _db.Frames
                .Include(f => f.MaterialAssignments)
                .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.ProductId == id, cancellationToken);

            if (frame == null)
            {
                frame = new Frame
                {
                    ProductId = id,
                    TenantId = tenantId
                };
                _db.Frames.Add(frame);
            }
            frame.Model = dto.Frame.Model ?? string.Empty;
            frame.Color = dto.Frame.Color;
            frame.Material = dto.Frame.Material;
            frame.Gender = dto.Frame.Gender;
            frame.Shape = dto.Frame.Shape;
            frame.EyeSize = dto.Frame.EyeSize;
            frame.Bridge = dto.Frame.Bridge;
            frame.Temple = dto.Frame.Temple;
            frame.MeasureB = dto.Frame.MeasureB;
            frame.Ed = dto.Frame.Ed;
            frame.ManufacturerCode = dto.Frame.ManufacturerCode;
            frame.InternalCode = dto.Frame.InternalCode;

            frame.ShapeId = dto.Frame.ShapeId;
            frame.GenderId = dto.Frame.GenderId;
            frame.MountTypeId = dto.Frame.MountTypeId;
            frame.PrimaryColorId = dto.Frame.PrimaryColorId;

            if (dto.Frame.MaterialIds != null)
            {
                _db.FrameMaterialAssignments.RemoveRange(frame.MaterialAssignments);
                frame.MaterialAssignments.Clear();

                foreach (var matId in dto.Frame.MaterialIds.Distinct())
                {
                    frame.MaterialAssignments.Add(new FrameMaterialAssignment
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        FrameId = id,
                        MaterialId = matId,
                        IsMain = true
                    });
                }
            }
        }

        // Atualizar Lens se aplicável
        if (dto.Lens != null)
        {
            var lens = await _db.Lenses
                .Include(l => l.TreatmentAssignments)
                .FirstOrDefaultAsync(l => l.TenantId == tenantId && l.ProductId == id, cancellationToken);

            if (lens == null)
            {
                lens = new Lens
                {
                    ProductId = id,
                    TenantId = tenantId
                };
                _db.Lenses.Add(lens);
            }
            lens.Manufacturer = dto.Lens.Manufacturer ?? string.Empty;
            lens.Line = dto.Lens.Line;
            lens.LensType = dto.Lens.LensType;
            lens.Index = dto.Lens.Index;
            lens.Material = dto.Lens.Material;
            lens.BlueLight = dto.Lens.BlueLight;
            lens.Photosensitive = dto.Lens.Photosensitive;
            lens.Polarized = dto.Lens.Polarized;
            lens.AntiReflective = dto.Lens.AntiReflective;
            lens.WarrantyMonths = dto.Lens.WarrantyMonths;

            lens.ManufacturerId = dto.Lens.ManufacturerId;
            lens.LineId = dto.Lens.LineId;
            lens.DesignId = dto.Lens.DesignId;
            lens.MaterialId = dto.Lens.MaterialId;
            lens.RefractiveIndexId = dto.Lens.RefractiveIndexId;

            if (dto.Lens.TreatmentIds != null)
            {
                _db.LensTreatmentAssignments.RemoveRange(lens.TreatmentAssignments);
                lens.TreatmentAssignments.Clear();

                foreach (var treatId in dto.Lens.TreatmentIds.Distinct())
                {
                    lens.TreatmentAssignments.Add(new LensTreatmentAssignment
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        LensId = id,
                        TreatmentId = treatId
                    });
                }
            }
        }

        // Atualizar Fiscal Profile
        if (dto.FiscalProfile != null)
        {
            var fiscal = await _db.ProductFiscalProfiles.FirstOrDefaultAsync(f => f.TenantId == tenantId && f.ProductId == id, cancellationToken);
            if (fiscal == null)
            {
                fiscal = new ProductFiscalProfile
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = id,
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId
                };
                _db.ProductFiscalProfiles.Add(fiscal);
            }
            fiscal.Ncm = dto.FiscalProfile.Ncm;
            fiscal.Cest = dto.FiscalProfile.Cest;
            fiscal.OriginCode = dto.FiscalProfile.OriginCode;
            fiscal.TaxUnit = dto.FiscalProfile.TaxUnit ?? "UN";
            fiscal.CfopSaidaInterna = dto.FiscalProfile.CfopSaidaInterna;
            fiscal.UpdatedAt = DateTimeOffset.UtcNow;
            fiscal.UpdatedBy = userId;
        }

        // Atualizar Barcodes
        if (dto.Barcodes != null)
        {
            var existingBarcodes = await _db.ProductBarcodes
                .Where(b => b.TenantId == tenantId && b.ProductId == id && b.DeletedAt == null)
                .ToListAsync(cancellationToken);

            var seenBarcodeIds = new HashSet<Guid>();

            foreach (var bDto in dto.Barcodes)
            {
                if (string.IsNullOrWhiteSpace(bDto.Barcode)) continue;

                ProductBarcode? barcodeEntity = null;
                if (bDto.Id.HasValue)
                {
                    barcodeEntity = existingBarcodes.FirstOrDefault(b => b.Id == bDto.Id.Value);
                }

                if (barcodeEntity == null)
                {
                    barcodeEntity = new ProductBarcode
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        ProductId = id,
                        Barcode = bDto.Barcode.Trim(),
                        Type = string.IsNullOrWhiteSpace(bDto.Type) ? "ean" : bDto.Type,
                        IsPrimary = bDto.IsPrimary,
                        CreatedAt = DateTimeOffset.UtcNow,
                        CreatedBy = userId
                    };
                    _db.ProductBarcodes.Add(barcodeEntity);
                }
                else
                {
                    barcodeEntity.Barcode = bDto.Barcode.Trim();
                    barcodeEntity.Type = string.IsNullOrWhiteSpace(bDto.Type) ? "ean" : bDto.Type;
                    barcodeEntity.IsPrimary = bDto.IsPrimary;
                    barcodeEntity.UpdatedAt = DateTimeOffset.UtcNow;
                    barcodeEntity.UpdatedBy = userId;
                }
                seenBarcodeIds.Add(barcodeEntity.Id);
            }

            foreach (var existing in existingBarcodes)
            {
                if (!seenBarcodeIds.Contains(existing.Id))
                {
                    existing.DeletedAt = DateTimeOffset.UtcNow;
                    existing.UpdatedBy = userId;
                }
            }
        }

        // Atualizar Fornecedores
        if (dto.Suppliers != null)
        {
            var existingSuppliers = await _db.ProductSuppliers
                .Where(ps => ps.TenantId == tenantId && ps.ProductId == id && ps.DeletedAt == null)
                .ToListAsync(cancellationToken);

            var seenSupplierIds = new HashSet<Guid>();

            foreach (var sDto in dto.Suppliers)
            {
                ProductSupplier? supplierEntity = null;
                if (sDto.Id.HasValue)
                {
                    supplierEntity = existingSuppliers.FirstOrDefault(ps => ps.Id == sDto.Id.Value);
                }

                if (supplierEntity == null)
                {
                    supplierEntity = new ProductSupplier
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        ProductId = id,
                        SupplierId = sDto.SupplierId,
                        SupplierProductCode = sDto.SupplierProductCode,
                        SupplierReference = sDto.SupplierReference,
                        LastCost = sDto.LastCost,
                        LeadTimeDays = sDto.LeadTimeDays,
                        IsPreferred = sDto.IsPreferred,
                        Notes = sDto.Notes,
                        CreatedAt = DateTimeOffset.UtcNow,
                        CreatedBy = userId
                    };
                    _db.ProductSuppliers.Add(supplierEntity);
                }
                else
                {
                    supplierEntity.SupplierId = sDto.SupplierId;
                    supplierEntity.SupplierProductCode = sDto.SupplierProductCode;
                    supplierEntity.SupplierReference = sDto.SupplierReference;
                    supplierEntity.LastCost = sDto.LastCost;
                    supplierEntity.LeadTimeDays = sDto.LeadTimeDays;
                    supplierEntity.IsPreferred = sDto.IsPreferred;
                    supplierEntity.Notes = sDto.Notes;
                    supplierEntity.UpdatedAt = DateTimeOffset.UtcNow;
                    supplierEntity.UpdatedBy = userId;
                }
                seenSupplierIds.Add(supplierEntity.Id);
            }

            foreach (var existing in existingSuppliers)
            {
                if (!seenSupplierIds.Contains(existing.Id))
                {
                    existing.DeletedAt = DateTimeOffset.UtcNow;
                    existing.UpdatedBy = userId;
                }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.updated", "Product", product.Id, userId,
            before: before,
            after: new { product.Name, product.Sku, product.Price, product.Status, product.Version },
            cancellationToken: cancellationToken);

        return await GetProductById(id, cancellationToken);
    }

    [HttpPut("products/{id:guid}/general")]
    [RequirePermission(Permissions.Products.Edit)]
    public async Task<IActionResult> UpdateProductGeneral(Guid id, [FromBody] UpdateProductGeneralRequest dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (product == null) return NotFound(new { code = "NOT_FOUND", message = "Produto não encontrado" });

        if (dto.Version != 0 && product.Version != dto.Version)
        {
            return Conflict(new {
                code = "CONCURRENCY_CONFLICT",
                message = "O produto foi modificado por outro usuário. Recarregue a página para obter os dados mais recentes.",
                currentVersion = product.Version,
                providedVersion = dto.Version
            });
        }

        var validationResult = await MasterDataValidator.ValidateProductGeneralAsync(
            _db, tenantId, dto.BrandId, dto.ModelId, dto.CategoryId, dto.CollectionId, product, cancellationToken);

        if (!validationResult.IsSuccess)
        {
            var code = validationResult.Error?.Contains("MODEL_DOES_NOT_BELONG_TO_BRAND") == true
                ? "MODEL_DOES_NOT_BELONG_TO_BRAND"
                : (validationResult.Error?.Contains("INVALID_TAXONOMY_PARENT") == true ? "INVALID_TAXONOMY_PARENT" : "VALIDATION_ERROR");

            return UnprocessableEntity(new { code = code, message = validationResult.Error });
        }

        var before = new { product.Name, product.Sku, product.BrandId, product.ModelId, product.CategoryId, product.CollectionId, product.Status, product.StockControl, product.Version };

        product.Name = dto.Name;
        product.Sku = dto.Sku;
        product.Description = dto.Description;
        product.BrandId = dto.BrandId;
        product.ModelId = dto.ModelId;
        product.CategoryId = dto.CategoryId;
        product.CollectionId = dto.CollectionId;
        if (!string.IsNullOrWhiteSpace(dto.Status)) product.Status = dto.Status;
        product.StockControl = dto.StockControl;
        if (!string.IsNullOrWhiteSpace(dto.ProductType)) product.ProductType = dto.ProductType;

        product.Version += 1;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        product.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.general.updated", "Product", product.Id, userId,
            before: before,
            after: new { product.Name, product.Sku, product.BrandId, product.ModelId, product.CategoryId, product.Status, product.StockControl, product.Version },
            cancellationToken: cancellationToken);

        return await GetProductById(id, cancellationToken);
    }

    [HttpPut("products/{id:guid}/optical-specification")]
    [RequirePermission(Permissions.Products.Edit)]
    public async Task<IActionResult> UpdateProductOpticalSpecification(Guid id, [FromBody] UpdateProductOpticalSpecificationRequest dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (product == null) return NotFound(new { code = "NOT_FOUND", message = "Produto não encontrado" });

        if (dto.Version != 0 && product.Version != dto.Version)
        {
            return Conflict(new {
                code = "CONCURRENCY_CONFLICT",
                message = "O produto foi modificado por outro usuário. Recarregue a página para obter os dados mais recentes.",
                currentVersion = product.Version,
                providedVersion = dto.Version
            });
        }

        Frame? currentFrame = null;
        List<Guid>? currentMaterialIds = null;
        if (dto.Frame != null)
        {
            currentFrame = await _db.Frames.AsNoTracking().FirstOrDefaultAsync(f => f.TenantId == tenantId && f.ProductId == id, cancellationToken);
            currentMaterialIds = await _db.FrameMaterialAssignments.AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.FrameId == id)
                .Select(a => a.MaterialId)
                .ToListAsync(cancellationToken);

            var frameVal = await MasterDataValidator.ValidateOpticalFrameAsync(
                _db, tenantId, dto.Frame.ShapeId, dto.Frame.GenderId, dto.Frame.MountTypeId, dto.Frame.PrimaryColorId, dto.Frame.MaterialIds, currentFrame, currentMaterialIds, cancellationToken);
            if (!frameVal.IsSuccess)
                return UnprocessableEntity(new { code = "VALIDATION_ERROR", message = frameVal.Error });
        }

        Lens? currentLens = null;
        List<Guid>? currentTreatmentIds = null;
        if (dto.Lens != null)
        {
            currentLens = await _db.Lenses.AsNoTracking().FirstOrDefaultAsync(l => l.TenantId == tenantId && l.ProductId == id, cancellationToken);
            currentTreatmentIds = await _db.LensTreatmentAssignments.AsNoTracking()
                .Where(a => a.TenantId == tenantId && a.LensId == id)
                .Select(a => a.TreatmentId)
                .ToListAsync(cancellationToken);

            var lensVal = await MasterDataValidator.ValidateOpticalLensAsync(
                _db, tenantId, dto.Lens.ManufacturerId, dto.Lens.LineId, dto.Lens.DesignId, dto.Lens.MaterialId, dto.Lens.RefractiveIndexId, dto.Lens.TreatmentIds, currentLens, currentTreatmentIds, cancellationToken);
            if (!lensVal.IsSuccess)
            {
                var code = lensVal.Error?.Contains("LENS_LINE_DOES_NOT_BELONG_TO_MANUFACTURER") == true
                    ? "LENS_LINE_DOES_NOT_BELONG_TO_MANUFACTURER"
                    : "VALIDATION_ERROR";
                return UnprocessableEntity(new { code = code, message = lensVal.Error });
            }
        }

        if (!string.IsNullOrWhiteSpace(dto.ProductType))
            product.ProductType = dto.ProductType;

        if (dto.Frame != null)
        {
            var frame = await _db.Frames
                .Include(f => f.MaterialAssignments)
                .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.ProductId == id, cancellationToken);

            if (frame == null)
            {
                frame = new Frame { ProductId = id, TenantId = tenantId };
                _db.Frames.Add(frame);
            }

            // Preservar legado existente caso DTO não forneça sobrescrita explícita
            if (dto.Frame.Model != null) frame.Model = dto.Frame.Model;
            if (dto.Frame.Color != null) frame.Color = dto.Frame.Color;
            if (dto.Frame.Material != null) frame.Material = dto.Frame.Material;
            if (dto.Frame.Gender != null) frame.Gender = dto.Frame.Gender;
            if (dto.Frame.Shape != null) frame.Shape = dto.Frame.Shape;

            frame.EyeSize = dto.Frame.EyeSize;
            frame.Bridge = dto.Frame.Bridge;
            frame.Temple = dto.Frame.Temple;
            frame.MeasureB = dto.Frame.MeasureB;
            frame.Ed = dto.Frame.Ed;
            frame.ManufacturerCode = dto.Frame.ManufacturerCode;
            frame.InternalCode = dto.Frame.InternalCode;

            frame.ShapeId = dto.Frame.ShapeId;
            frame.GenderId = dto.Frame.GenderId;
            frame.MountTypeId = dto.Frame.MountTypeId;
            frame.PrimaryColorId = dto.Frame.PrimaryColorId;

            // N:N - Item 2: Se omitido (null), NÃO altera. Se enviado como [] ou com IDs, atualiza atomicamente.
            if (dto.Frame.MaterialIds != null)
            {
                var existingAssignments = await _db.FrameMaterialAssignments
                    .Where(a => a.TenantId == tenantId && a.FrameId == id)
                    .ToListAsync(cancellationToken);

                if (existingAssignments.Count > 0)
                {
                    _db.FrameMaterialAssignments.RemoveRange(existingAssignments);
                }

                foreach (var matId in dto.Frame.MaterialIds.Distinct())
                {
                    _db.FrameMaterialAssignments.Add(new FrameMaterialAssignment
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        FrameId = id,
                        MaterialId = matId,
                        IsMain = true
                    });
                }
            }
        }

        if (dto.Lens != null)
        {
            var lens = await _db.Lenses
                .Include(l => l.TreatmentAssignments)
                .FirstOrDefaultAsync(l => l.TenantId == tenantId && l.ProductId == id, cancellationToken);

            if (lens == null)
            {
                lens = new Lens { ProductId = id, TenantId = tenantId };
                _db.Lenses.Add(lens);
            }

            if (dto.Lens.Manufacturer != null) lens.Manufacturer = dto.Lens.Manufacturer;
            if (dto.Lens.Line != null) lens.Line = dto.Lens.Line;
            if (dto.Lens.LensType != null) lens.LensType = dto.Lens.LensType;
            if (dto.Lens.Index != null) lens.Index = dto.Lens.Index;
            if (dto.Lens.Material != null) lens.Material = dto.Lens.Material;

            lens.BlueLight = dto.Lens.BlueLight;
            lens.Photosensitive = dto.Lens.Photosensitive;
            lens.Polarized = dto.Lens.Polarized;
            lens.AntiReflective = dto.Lens.AntiReflective;
            lens.WarrantyMonths = dto.Lens.WarrantyMonths;

            lens.ManufacturerId = dto.Lens.ManufacturerId;
            lens.LineId = dto.Lens.LineId;
            lens.DesignId = dto.Lens.DesignId;
            lens.MaterialId = dto.Lens.MaterialId;
            lens.RefractiveIndexId = dto.Lens.RefractiveIndexId;

            // N:N - Item 2: Se omitido (null), NÃO altera. Se enviado como [] ou com IDs, atualiza atomicamente.
            if (dto.Lens.TreatmentIds != null)
            {
                var existingAssignments = await _db.LensTreatmentAssignments
                    .Where(a => a.TenantId == tenantId && a.LensId == id)
                    .ToListAsync(cancellationToken);

                if (existingAssignments.Count > 0)
                {
                    _db.LensTreatmentAssignments.RemoveRange(existingAssignments);
                }

                foreach (var treatId in dto.Lens.TreatmentIds.Distinct())
                {
                    _db.LensTreatmentAssignments.Add(new LensTreatmentAssignment
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        LensId = id,
                        TreatmentId = treatId
                    });
                }
            }
        }

        product.Version += 1;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        product.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.optical.updated", "Product", product.Id, userId,
            before: null,
            after: new { product.ProductType, product.Version },
            cancellationToken: cancellationToken);

        return await GetProductById(id, cancellationToken);
    }

    [HttpPut("products/{id:guid}/commercial")]
    [RequirePermission(Permissions.Pricing.Manage)]
    public async Task<IActionResult> UpdateProductCommercial(Guid id, [FromBody] UpdateProductCommercialRequest dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (product == null) return NotFound(new { message = "Produto não encontrado" });

        if (dto.Version != 0 && product.Version != dto.Version)
        {
            return Conflict(new {
                message = "O produto foi modificado por outro usuário. Recarregue a página para obter os dados mais recentes.",
                currentVersion = product.Version,
                providedVersion = dto.Version
            });
        }

        var before = new { product.Price, product.Cost, product.Version };

        product.Price = dto.Price;
        if (dto.Cost.HasValue) product.Cost = dto.Cost.Value;

        product.Version += 1;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        product.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.commercial.updated", "Product", product.Id, userId,
            before: before,
            after: new { product.Price, product.Cost, product.Version },
            cancellationToken: cancellationToken);

        return await GetProductById(id, cancellationToken);
    }

    [HttpPut("products/{id:guid}/fiscal")]
    [RequirePermission(Permissions.Products.Edit)]
    public async Task<IActionResult> UpdateProductFiscal(Guid id, [FromBody] UpdateProductFiscalRequest dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (product == null) return NotFound(new { message = "Produto não encontrado" });

        if (dto.Version != 0 && product.Version != dto.Version)
        {
            return Conflict(new {
                message = "O produto foi modificado por outro usuário. Recarregue a página para obter os dados mais recentes.",
                currentVersion = product.Version,
                providedVersion = dto.Version
            });
        }

        var fiscal = await _db.ProductFiscalProfiles.FirstOrDefaultAsync(f => f.TenantId == tenantId && f.ProductId == id, cancellationToken);
        if (fiscal == null)
        {
            fiscal = new ProductFiscalProfile
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ProductId = id,
                CreatedAt = DateTimeOffset.UtcNow,
                CreatedBy = userId
            };
            _db.ProductFiscalProfiles.Add(fiscal);
        }

        fiscal.Ncm = dto.Ncm;
        fiscal.Cest = dto.Cest;
        fiscal.OriginCode = dto.OriginCode;
        fiscal.TaxUnit = dto.TaxUnit ?? "UN";
        fiscal.CfopSaidaInterna = dto.CfopSaidaInterna;
        fiscal.UpdatedAt = DateTimeOffset.UtcNow;
        fiscal.UpdatedBy = userId;

        product.Version += 1;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        product.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.fiscal.updated", "Product", product.Id, userId,
            before: null,
            after: new { fiscal.Ncm, fiscal.Cest, fiscal.OriginCode, product.Version },
            cancellationToken: cancellationToken);

        return await GetProductById(id, cancellationToken);
    }

    [HttpPost("products/{id:guid}/barcodes")]
    [RequirePermission(Permissions.Products.Edit)]
    public async Task<IActionResult> AddProductBarcode(Guid id, [FromBody] AddProductBarcodeRequest dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);
        if (product == null) return NotFound(new { message = "Produto não encontrado" });

        string normalizedGtin = string.Empty;
        string gtinError = string.Empty;
        if (string.IsNullOrWhiteSpace(dto.Barcode) || !GtinValidator.IsValid(dto.Barcode, out normalizedGtin, out gtinError))
        {
            return BadRequest(new { message = $"Código de barras inválido. {gtinError}" });
        }

        var exists = await _db.ProductBarcodes
            .AnyAsync(b => b.TenantId == tenantId && b.Barcode == normalizedGtin && b.DeletedAt == null, cancellationToken);
        if (exists)
        {
            return BadRequest(new { message = "Este código de barras já está em uso neste tenant." });
        }

        if (dto.IsPrimary)
        {
            var currentPrimaries = await _db.ProductBarcodes
                .Where(b => b.TenantId == tenantId && b.ProductId == id && b.IsPrimary && b.DeletedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var p in currentPrimaries)
            {
                p.IsPrimary = false;
                p.UpdatedAt = DateTimeOffset.UtcNow;
                p.UpdatedBy = userId;
            }
        }

        var barcodeEntity = new ProductBarcode
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = id,
            Barcode = normalizedGtin,
            Type = string.IsNullOrWhiteSpace(dto.Type) ? "ean" : dto.Type,
            IsPrimary = dto.IsPrimary,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.ProductBarcodes.Add(barcodeEntity);

        product.Version += 1;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        product.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.barcode.added", "ProductBarcode", barcodeEntity.Id, userId,
            before: null,
            after: new { barcodeEntity.Barcode, barcodeEntity.Type, barcodeEntity.IsPrimary },
            cancellationToken: cancellationToken);

        return await GetProductById(id, cancellationToken);
    }

    [HttpDelete("products/{id:guid}/barcodes/{barcodeId:guid}")]
    [RequirePermission(Permissions.Products.Edit)]
    public async Task<IActionResult> DeleteProductBarcode(Guid id, Guid barcodeId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var barcode = await _db.ProductBarcodes
            .FirstOrDefaultAsync(b => b.Id == barcodeId && b.ProductId == id && b.TenantId == tenantId && b.DeletedAt == null, cancellationToken);
        if (barcode == null) return NotFound(new { message = "Código de barras não encontrado" });

        barcode.DeletedAt = DateTimeOffset.UtcNow;
        barcode.UpdatedBy = userId;

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId, cancellationToken);
        if (product != null)
        {
            product.Version += 1;
            product.UpdatedAt = DateTimeOffset.UtcNow;
            product.UpdatedBy = userId;
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.barcode.deleted", "ProductBarcode", barcode.Id, userId,
            before: new { barcode.Barcode },
            after: null,
            cancellationToken: cancellationToken);

        return await GetProductById(id, cancellationToken);
    }

    [HttpPost("products/{id:guid}/suppliers")]
    [RequirePermission(Permissions.Suppliers.Manage)]
    public async Task<IActionResult> AddProductSupplier(Guid id, [FromBody] AddProductSupplierRequest dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);
        if (product == null) return NotFound(new { message = "Produto não encontrado" });

        var supplierExists = await _db.Suppliers
            .AnyAsync(s => s.Id == dto.SupplierId && s.TenantId == tenantId && s.DeletedAt == null, cancellationToken);
        if (!supplierExists) return BadRequest(new { message = "Fornecedor inválido ou inexistente." });

        if (dto.IsPreferred)
        {
            var currentPreferred = await _db.ProductSuppliers
                .Where(ps => ps.TenantId == tenantId && ps.ProductId == id && ps.IsPreferred && ps.DeletedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var p in currentPreferred)
            {
                p.IsPreferred = false;
                p.UpdatedAt = DateTimeOffset.UtcNow;
                p.UpdatedBy = userId;
            }
        }

        var entity = new ProductSupplier
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = id,
            SupplierId = dto.SupplierId,
            SupplierProductCode = dto.SupplierProductCode,
            SupplierReference = dto.SupplierReference,
            LastCost = dto.LastCost,
            LeadTimeDays = dto.LeadTimeDays,
            IsPreferred = dto.IsPreferred,
            Notes = dto.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.ProductSuppliers.Add(entity);

        product.Version += 1;
        product.UpdatedAt = DateTimeOffset.UtcNow;
        product.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.supplier.added", "ProductSupplier", entity.Id, userId,
            before: null,
            after: new { entity.SupplierId, entity.LastCost, entity.IsPreferred },
            cancellationToken: cancellationToken);

        return await GetProductById(id, cancellationToken);
    }

    [HttpDelete("products/{id:guid}/suppliers/{productSupplierId:guid}")]
    [RequirePermission(Permissions.Suppliers.Manage)]
    public async Task<IActionResult> DeleteProductSupplier(Guid id, Guid productSupplierId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var entity = await _db.ProductSuppliers
            .FirstOrDefaultAsync(ps => ps.Id == productSupplierId && ps.ProductId == id && ps.TenantId == tenantId && ps.DeletedAt == null, cancellationToken);
        if (entity == null) return NotFound(new { message = "Vínculo com fornecedor não encontrado" });

        entity.DeletedAt = DateTimeOffset.UtcNow;
        entity.UpdatedBy = userId;

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId, cancellationToken);
        if (product != null)
        {
            product.Version += 1;
            product.UpdatedAt = DateTimeOffset.UtcNow;
            product.UpdatedBy = userId;
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.supplier.deleted", "ProductSupplier", entity.Id, userId,
            before: new { entity.SupplierId },
            after: null,
            cancellationToken: cancellationToken);

        return await GetProductById(id, cancellationToken);
    }

    [HttpDelete("products/{id:guid}")]
    [RequirePermission(Permissions.Products.Delete)]
    public async Task<IActionResult> DeleteProduct(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId && p.DeletedAt == null, cancellationToken);

        if (product == null)
        {
            return NotFound(new { message = "Produto não encontrado" });
        }

        product.DeletedAt = DateTimeOffset.UtcNow;
        product.UpdatedBy = userId;
        product.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product.deleted", "Product", product.Id, userId,
            before: new { product.Id, product.Name },
            after: null,
            cancellationToken: cancellationToken);

        return Ok(new { success = true, message = "Produto excluído com sucesso" });
    }

    #region Suppliers (Fornecedores)

    [HttpPost("suppliers")]
    [RequirePermission(Permissions.Suppliers.Manage)]
    public async Task<IActionResult> CreateSupplier([FromBody] SupplierDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = dto.Name,
            Document = dto.Document,
            StateRegistration = dto.StateRegistration,
            Phone = dto.Phone,
            Email = dto.Email,
            Address = dto.Address,
            ContactName = dto.ContactName,
            SupplierType = dto.SupplierType,
            Notes = dto.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.Suppliers.Add(supplier);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "supplier.created", "Supplier", supplier.Id, userId, null,
            after: new { supplier.Id, supplier.Name, supplier.Document }, cancellationToken: cancellationToken);

        return Ok(supplier);
    }

    [HttpGet("suppliers")]
    [RequirePermission(Permissions.Suppliers.View)]
    public async Task<IActionResult> GetSuppliers(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var suppliers = await _db.Suppliers
            .Where(s => s.TenantId == tenantId && s.DeletedAt == null)
            .ToListAsync(cancellationToken);
        return Ok(suppliers);
    }

    [HttpGet("suppliers/{id:guid}")]
    [RequirePermission(Permissions.Suppliers.View)]
    public async Task<IActionResult> GetSupplier(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var supplier = await _db.Suppliers
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId && s.DeletedAt == null, cancellationToken);
        if (supplier == null) return NotFound();
        return Ok(supplier);
    }

    [HttpPut("suppliers/{id:guid}")]
    [RequirePermission(Permissions.Suppliers.Manage)]
    public async Task<IActionResult> UpdateSupplier(Guid id, [FromBody] SupplierDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var supplier = await _db.Suppliers
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId && s.DeletedAt == null, cancellationToken);
        if (supplier == null) return NotFound();

        var before = new { supplier.Name, supplier.Document, supplier.Active };

        supplier.Name = dto.Name;
        supplier.Document = dto.Document;
        supplier.StateRegistration = dto.StateRegistration;
        supplier.Phone = dto.Phone;
        supplier.Email = dto.Email;
        supplier.Address = dto.Address;
        supplier.ContactName = dto.ContactName;
        supplier.SupplierType = dto.SupplierType;
        supplier.Notes = dto.Notes;
        supplier.UpdatedAt = DateTimeOffset.UtcNow;
        supplier.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "supplier.updated", "Supplier", supplier.Id, userId, null,
            before: before, after: new { supplier.Name, supplier.Document, supplier.Active }, cancellationToken: cancellationToken);

        return Ok(supplier);
    }

    [HttpDelete("suppliers/{id:guid}")]
    [RequirePermission(Permissions.Suppliers.Manage)]
    public async Task<IActionResult> DeleteSupplier(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var supplier = await _db.Suppliers
            .FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId && s.DeletedAt == null, cancellationToken);
        if (supplier == null) return NotFound();

        supplier.DeletedAt = DateTimeOffset.UtcNow;
        supplier.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "supplier.deleted", "Supplier", supplier.Id, userId, null,
            before: new { supplier.Id, supplier.Name }, cancellationToken: cancellationToken);

        return NoContent();
    }

    #endregion

    #region Laboratories (Laboratórios)

    [HttpPost("laboratories")]
    [RequirePermission(Permissions.Laboratories.Manage)]
    public async Task<IActionResult> CreateLaboratory([FromBody] LaboratoryDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var lab = new Laboratory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = dto.Name,
            Document = dto.Document,
            Phone = dto.Phone,
            Whatsapp = dto.Whatsapp,
            Email = dto.Email,
            Address = dto.Address,
            City = dto.City,
            State = dto.State,
            ContactName = dto.ContactName,
            DefaultDeadlineDays = dto.DefaultDeadlineDays,
            Notes = dto.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.Laboratories.Add(lab);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "laboratory.created", "Laboratory", lab.Id, userId, null,
            after: new { lab.Id, lab.Name, lab.Document }, cancellationToken: cancellationToken);

        return Ok(lab);
    }

    [HttpGet("laboratories")]
    [RequirePermission(Permissions.Laboratories.View)]
    public async Task<IActionResult> GetLaboratories(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var labs = await _db.Laboratories
            .Where(l => l.TenantId == tenantId && l.DeletedAt == null)
            .ToListAsync(cancellationToken);
        return Ok(labs);
    }

    [HttpGet("laboratories/{id:guid}")]
    [RequirePermission(Permissions.Laboratories.View)]
    public async Task<IActionResult> GetLaboratory(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var lab = await _db.Laboratories
            .FirstOrDefaultAsync(l => l.Id == id && l.TenantId == tenantId && l.DeletedAt == null, cancellationToken);
        if (lab == null) return NotFound();
        return Ok(lab);
    }

    [HttpPut("laboratories/{id:guid}")]
    [RequirePermission(Permissions.Laboratories.Manage)]
    public async Task<IActionResult> UpdateLaboratory(Guid id, [FromBody] LaboratoryDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var lab = await _db.Laboratories
            .FirstOrDefaultAsync(l => l.Id == id && l.TenantId == tenantId && l.DeletedAt == null, cancellationToken);
        if (lab == null) return NotFound();

        var before = new { lab.Name, lab.Document, lab.Active };

        lab.Name = dto.Name;
        lab.Document = dto.Document;
        lab.Phone = dto.Phone;
        lab.Whatsapp = dto.Whatsapp;
        lab.Email = dto.Email;
        lab.Address = dto.Address;
        lab.City = dto.City;
        lab.State = dto.State;
        lab.ContactName = dto.ContactName;
        lab.DefaultDeadlineDays = dto.DefaultDeadlineDays;
        lab.Notes = dto.Notes;
        lab.UpdatedAt = DateTimeOffset.UtcNow;
        lab.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "laboratory.updated", "Laboratory", lab.Id, userId, null,
            before: before, after: new { lab.Name, lab.Document, lab.Active }, cancellationToken: cancellationToken);

        return Ok(lab);
    }

    [HttpDelete("laboratories/{id:guid}")]
    [RequirePermission(Permissions.Laboratories.Manage)]
    public async Task<IActionResult> DeleteLaboratory(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var lab = await _db.Laboratories
            .FirstOrDefaultAsync(l => l.Id == id && l.TenantId == tenantId && l.DeletedAt == null, cancellationToken);
        if (lab == null) return NotFound();

        lab.DeletedAt = DateTimeOffset.UtcNow;
        lab.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "laboratory.deleted", "Laboratory", lab.Id, userId, null,
            before: new { lab.Id, lab.Name }, cancellationToken: cancellationToken);

        return NoContent();
    }

    #endregion

    #region Frames (Armações)

    [HttpPost("frames")]
    [RequirePermission(Permissions.Products.Create)]
    public async Task<IActionResult> CreateFrame([FromBody] CreateFrameDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // Required check: ProductType must be "frame"
        if (dto.Product.ProductType != "frame")
        {
            return BadRequest(new { error = "O tipo do produto para armação deve ser 'frame'." });
        }

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Sku = dto.Product.Sku,
            Name = dto.Product.Name,
            Description = dto.Product.Description,
            BrandId = dto.Product.BrandId,
            CategoryId = dto.Product.CategoryId,
            CollectionId = dto.Product.CollectionId,
            Price = dto.Product.Price,
            Cost = dto.Product.Cost,
            StockControl = dto.Product.StockControl,
            ProductType = "frame",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.Products.Add(product);

        var frame = new Frame
        {
            ProductId = product.Id,
            TenantId = tenantId,
            Model = dto.Model,
            Color = dto.Color,
            Material = dto.Material,
            Gender = dto.Gender,
            Shape = dto.Shape,
            Bridge = dto.Bridge,
            Temple = dto.Temple,
            EyeSize = dto.EyeSize,
            ManufacturerCode = dto.ManufacturerCode,
            InternalCode = dto.InternalCode,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.Frames.Add(frame);
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "frame.created", "Product", product.Id, userId, dto.Product.BranchId,
            after: new { product.Id, product.Name, product.Sku, frame.Model }, cancellationToken: cancellationToken);

        return Ok(new { Product = product, Frame = frame });
    }

    [HttpGet("frames")]
    [RequirePermission(Permissions.Products.FramesView)]
    public async Task<IActionResult> GetFrames(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var frames = await _db.Frames
            .Include(f => f.Product)
            .Where(f => f.TenantId == tenantId && f.DeletedAt == null)
            .ToListAsync(cancellationToken);
        return Ok(frames);
    }

    #endregion

    #region Lenses (Lentes)

    [HttpPost("lenses")]
    [RequirePermission(Permissions.Products.Create)]
    public async Task<IActionResult> CreateLens([FromBody] CreateLensDto dto, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        // Required check: ProductType must be "lens"
        if (dto.Product.ProductType != "lens")
        {
            return BadRequest(new { error = "O tipo do produto para lente deve ser 'lens'." });
        }

        using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Sku = dto.Product.Sku,
            Name = dto.Product.Name,
            Description = dto.Product.Description,
            BrandId = dto.Product.BrandId,
            CategoryId = dto.Product.CategoryId,
            CollectionId = dto.Product.CollectionId,
            Price = dto.Product.Price,
            Cost = dto.Product.Cost,
            StockControl = dto.Product.StockControl,
            ProductType = "lens",
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.Products.Add(product);

        var lens = new Lens
        {
            ProductId = product.Id,
            TenantId = tenantId,
            Manufacturer = dto.Manufacturer,
            Line = dto.Line,
            LensType = dto.LensType,
            Index = dto.Index,
            Material = dto.Material,
            BlueLight = dto.BlueLight,
            Photosensitive = dto.Photosensitive,
            Polarized = dto.Polarized,
            AntiReflective = dto.AntiReflective,
            WarrantyMonths = dto.WarrantyMonths,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId
        };

        _db.Lenses.Add(lens);
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "lens.created", "Product", product.Id, userId, dto.Product.BranchId,
            after: new { product.Id, product.Name, product.Sku, lens.Manufacturer }, cancellationToken: cancellationToken);

        return Ok(new { Product = product, Lens = lens });
    }

    [HttpGet("lenses")]
    [RequirePermission(Permissions.Products.LensesView)]
    public async Task<IActionResult> GetLenses(CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var lenses = await _db.Lenses
            .Include(l => l.Product)
            .Where(l => l.TenantId == tenantId && l.DeletedAt == null)
            .ToListAsync(cancellationToken);
        return Ok(lenses);
    }

    #endregion

    [HttpGet("products/{productId:guid}/variants")]
    [Authorize]
    public async Task<IActionResult> GetProductVariants(Guid productId, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);

        var productExists = await _db.Products.AnyAsync(p => p.Id == productId && p.TenantId == tenantId, cancellationToken);
        if (!productExists) return NotFound(new { message = "Produto não encontrado ou não pertence a este tenant." });

        var variants = await _db.ProductVariants
            .AsNoTracking()
            .Where(v => v.ProductId == productId && v.TenantId == tenantId && v.DeletedAt == null && v.IsActive)
            .Select(v => new
            {
                v.Id,
                Name = v.Attributes ?? string.Join(" - ", new[] { v.Color, v.Size }.Where(x => !string.IsNullOrWhiteSpace(x))),
                v.Sku,
                v.Color,
                v.Size,
                v.IsActive
            })
            .ToListAsync(cancellationToken);

        return Ok(variants);
    }
}

public sealed class SupplierDto
{
    public string Name { get; set; } = string.Empty;
    public string? Document { get; set; }
    public string? StateRegistration { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? ContactName { get; set; }
    public string? SupplierType { get; set; }
    public bool Active { get; set; } = true;
    public string? Notes { get; set; }
}

public sealed class LaboratoryDto
{
    public string Name { get; set; } = string.Empty;
    public string? Document { get; set; }
    public string? Phone { get; set; }
    public string? Whatsapp { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? ContactName { get; set; }
    public int DefaultDeadlineDays { get; set; } = 5;
    public bool Active { get; set; } = true;
    public string? Notes { get; set; }
}

public sealed class ProductPartDto
{
    public Guid BranchId { get; set; }
    public string? Sku { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? BrandId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? CollectionId { get; set; }
    public decimal? Price { get; set; }
    public decimal? Cost { get; set; }
    public bool StockControl { get; set; } = true;
    public string ProductType { get; set; } = string.Empty;
}

public sealed class CreateFrameDto
{
    public ProductPartDto Product { get; set; } = null!;
    public string Model { get; set; } = string.Empty;
    public string? Color { get; set; }
    public string? Material { get; set; }
    public string? Gender { get; set; }
    public string? Shape { get; set; }
    public int? Bridge { get; set; }
    public int? Temple { get; set; }
    public int? EyeSize { get; set; }
    public string? ManufacturerCode { get; set; }
    public string? InternalCode { get; set; }
}

public sealed class ProductUpsertDto
{
    public string? Sku { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? BrandId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? CollectionId { get; set; }
    public string? Status { get; set; } = "active";
    public decimal? Price { get; set; }
    public decimal? Cost { get; set; }
    public bool StockControl { get; set; } = true;
    public string? TaxProfile { get; set; }
    public string? Attributes { get; set; }
    public string? ProductType { get; set; } = "frame";
}

public sealed class CreateLensDto
{
    public ProductPartDto Product { get; set; } = null!;
    public string Manufacturer { get; set; } = string.Empty;
    public string? Line { get; set; }
    public string? LensType { get; set; }
    public decimal? Index { get; set; }
    public string? Material { get; set; }
    public bool BlueLight { get; set; }
    public bool Photosensitive { get; set; }
    public bool Polarized { get; set; }
    public bool AntiReflective { get; set; }
    public int? WarrantyMonths { get; set; }
}
