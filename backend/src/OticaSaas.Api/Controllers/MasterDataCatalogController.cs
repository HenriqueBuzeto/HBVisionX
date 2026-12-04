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
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/catalog")]
public sealed class MasterDataCatalogController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly AuditLogService _audit;

    public MasterDataCatalogController(AppDbContext db, AuditLogService audit)
    {
        _db = db;
        _audit = audit;
    }

    #region Lookups e Cascading Queries (Itens 6 e 34)

    [HttpGet("lookup/brands")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupBrands(
        [FromQuery] string? q = null,
        [FromQuery] bool activeOnly = true,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.ProductBrands.AsNoTracking().Where(b => b.TenantId == tenantId && b.DeletedAt == null);

        if (activeOnly)
            query = query.Where(b => b.IsActive);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToUpperInvariant();
            query = query.Where(b => b.NormalizedName.Contains(search) || (b.Code != null && b.Code.ToUpper().Contains(search)));
        }

        var list = await query
            .OrderBy(b => b.Name)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(b => new MasterDataLookupDto(b.Id, b.Name, b.Code, b.IsActive, b.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/models")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupModels(
        [FromQuery] Guid? brandId = null,
        [FromQuery] string? q = null,
        [FromQuery] bool activeOnly = true,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.ProductModels.AsNoTracking().Where(m => m.TenantId == tenantId && m.DeletedAt == null);

        if (brandId.HasValue)
            query = query.Where(m => m.BrandId == brandId.Value);

        if (activeOnly)
            query = query.Where(m => m.IsActive);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToUpperInvariant();
            query = query.Where(m => m.NormalizedCode.Contains(search) || m.Name.ToUpper().Contains(search));
        }

        var list = await query
            .OrderBy(m => m.Name)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(m => new MasterDataLookupDto(m.Id, $"{m.Code} - {m.Name}", m.Code, m.IsActive, m.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/categories")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupCategories(
        [FromQuery] string? nodeType = null,
        [FromQuery] Guid? parentId = null,
        [FromQuery] string? q = null,
        [FromQuery] bool activeOnly = true,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.ProductCategories.AsNoTracking().Where(c => c.TenantId == tenantId && c.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(nodeType))
            query = query.Where(c => c.NodeType == nodeType.ToUpperInvariant());

        if (parentId.HasValue)
            query = query.Where(c => c.ParentId == parentId.Value);

        if (activeOnly)
            query = query.Where(c => c.IsActive);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToUpperInvariant();
            query = query.Where(c => c.NormalizedName.Contains(search) || (c.Code != null && c.Code.ToUpper().Contains(search)));
        }

        var list = await query
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(c => new ProductCategoryLookupDto(c.Id, c.Name, c.Code, c.NodeType, c.ParentId, c.IsActive, c.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/collections")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupCollections(
        [FromQuery] string? q = null,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.ProductCollections.AsNoTracking().Where(c => c.TenantId == tenantId && c.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLowerInvariant();
            query = query.Where(c => c.Name.ToLower().Contains(search));
        }

        var list = await query
            .OrderBy(c => c.Name)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(c => new ProductCollectionLookupDto(c.Id, c.Name))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/frame-materials")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupFrameMaterials(
        [FromQuery] string? q = null,
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.FrameMaterials.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (activeOnly) query = query.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToUpperInvariant();
            query = query.Where(x => x.NormalizedName.Contains(search));
        }

        var list = await query
            .OrderBy(x => x.Name)
            .Select(x => new FrameMaterialDto(x.Id, x.Name, x.Code, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/catalog-colors")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupCatalogColors(
        [FromQuery] string? q = null,
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.CatalogColors.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (activeOnly) query = query.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToUpperInvariant();
            query = query.Where(x => x.NormalizedName.Contains(search));
        }

        var list = await query
            .OrderBy(x => x.Name)
            .Select(x => new CatalogColorDto(x.Id, x.Name, x.HexCode, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/frame-shapes")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupFrameShapes(
        [FromQuery] string? q = null,
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.FrameShapes.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (activeOnly) query = query.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToUpperInvariant();
            query = query.Where(x => x.NormalizedName.Contains(search));
        }

        var list = await query
            .OrderBy(x => x.Name)
            .Select(x => new FrameShapeDto(x.Id, x.Name, x.Code, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/catalog-genders")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupCatalogGenders(
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.CatalogGenders.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (activeOnly) query = query.Where(x => x.IsActive);

        var list = await query
            .OrderBy(x => x.Name)
            .Select(x => new CatalogGenderDto(x.Id, x.Name, x.Code, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/frame-mount-types")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupFrameMountTypes(
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.FrameMountTypes.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (activeOnly) query = query.Where(x => x.IsActive);

        var list = await query
            .OrderBy(x => x.Name)
            .Select(x => new FrameMountTypeDto(x.Id, x.Name, x.Code, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/lens-manufacturers")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupLensManufacturers(
        [FromQuery] string? q = null,
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.LensManufacturers.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (activeOnly) query = query.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToUpperInvariant();
            query = query.Where(x => x.NormalizedName.Contains(search));
        }

        var list = await query
            .OrderBy(x => x.Name)
            .Select(x => new LensManufacturerDto(x.Id, x.Name, x.Code, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/lens-lines")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupLensLines(
        [FromQuery] Guid? manufacturerId = null,
        [FromQuery] string? q = null,
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.LensLines.AsNoTracking().Include(l => l.Manufacturer).Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (manufacturerId.HasValue)
            query = query.Where(x => x.ManufacturerId == manufacturerId.Value);

        if (activeOnly) query = query.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToUpperInvariant();
            query = query.Where(x => x.NormalizedName.Contains(search));
        }

        var list = await query
            .OrderBy(x => x.Name)
            .Select(x => new LensLineDto(x.Id, x.ManufacturerId, x.Manufacturer != null ? x.Manufacturer.Name : string.Empty, x.Name, x.Code, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/lens-designs")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupLensDesigns(
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.LensDesigns.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (activeOnly) query = query.Where(x => x.IsActive);

        var list = await query
            .OrderBy(x => x.Name)
            .Select(x => new LensDesignDto(x.Id, x.Name, x.Code, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/lens-materials")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupLensMaterials(
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.LensMaterials.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (activeOnly) query = query.Where(x => x.IsActive);

        var list = await query
            .OrderBy(x => x.Name)
            .Select(x => new LensMaterialDto(x.Id, x.Name, x.DefaultIndex, x.AbbeValue, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/lens-refractive-indexes")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupLensRefractiveIndexes(
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.LensRefractiveIndexes.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (activeOnly) query = query.Where(x => x.IsActive);

        var list = await query
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Value)
            .Select(x => new LensRefractiveIndexDto(x.Id, x.Value, x.Label, x.SortOrder, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    [HttpGet("lookup/lens-treatments")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> LookupLensTreatments(
        [FromQuery] string? category = null,
        [FromQuery] bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.LensTreatments.AsNoTracking().Where(x => x.TenantId == tenantId && x.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(x => x.Category == category.ToUpperInvariant());

        if (activeOnly) query = query.Where(x => x.IsActive);

        var list = await query
            .OrderBy(x => x.Name)
            .Select(x => new LensTreatmentDto(x.Id, x.Name, x.Category, x.IsActive, x.Version))
            .ToListAsync(cancellationToken);

        return Ok(list);
    }

    #endregion

    #region Brands (Item 3)

    [HttpGet("brands")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> GetBrands(
        [FromQuery] string? q = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.ProductBrands.AsNoTracking().Where(b => b.TenantId == tenantId && b.DeletedAt == null);

        if (isActive.HasValue)
            query = query.Where(b => b.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToUpperInvariant();
            query = query.Where(b => b.NormalizedName.Contains(search) || (b.Code != null && b.Code.ToUpper().Contains(search)));
        }

        var total = await query.CountAsync(cancellationToken);
        var brands = await query
            .Include(b => b.DefaultSupplier)
            .Include(b => b.BrandSuppliers.Where(bs => bs.DeletedAt == null))
                .ThenInclude(bs => bs.Supplier)
            .OrderBy(b => b.Name)
            .Skip((Math.Max(1, page) - 1) * pageSize)
            .Take(Math.Clamp(pageSize, 1, 100))
            .ToListAsync(cancellationToken);

        var brandIds = brands.Select(b => b.Id).ToList();
        var usageCounts = await _db.Products
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.BrandId.HasValue && brandIds.Contains(p.BrandId.Value) && p.DeletedAt == null)
            .GroupBy(p => p.BrandId!.Value)
            .Select(g => new { BrandId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.BrandId, x => x.Count, cancellationToken);

        var items = brands.Select(b => new ProductBrandAdminDto(
            b.Id,
            b.Name,
            b.Code,
            b.NormalizedName,
            b.ManufacturerName,
            b.Segment,
            b.DefaultSupplierId,
            b.DefaultSupplier?.Name,
            b.DefaultWarrantyMonths,
            b.SuggestedMarkupPercent,
            b.RepresentativeName,
            b.RepresentativePhone,
            b.RepresentativeEmail,
            b.Notes,
            b.IsActive,
            b.Version,
            usageCounts.GetValueOrDefault(b.Id, 0),
            b.BrandSuppliers.Where(bs => bs.DeletedAt == null).Select(bs => new BrandSupplierItemDto(
                bs.Id,
                bs.SupplierId,
                bs.Supplier?.Name ?? "Fornecedor",
                bs.IsDefault,
                bs.IsActive,
                bs.Notes
            )).ToList(),
            b.CreatedAt,
            b.UpdatedAt
        )).ToList();

        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("brands/{id:guid}")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> GetBrandById(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var b = await _db.ProductBrands
            .AsNoTracking()
            .Include(x => x.DefaultSupplier)
            .Include(x => x.BrandSuppliers.Where(bs => bs.DeletedAt == null))
                .ThenInclude(bs => bs.Supplier)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (b == null) return NotFound(new { code = "NOT_FOUND", message = "Marca não encontrada." });

        var usageCount = await _db.Products.CountAsync(p => p.TenantId == tenantId && p.BrandId == id && p.DeletedAt == null, cancellationToken);

        var suppliers = b.BrandSuppliers.Where(bs => bs.DeletedAt == null).Select(bs => new BrandSupplierItemDto(
            bs.Id,
            bs.SupplierId,
            bs.Supplier?.Name ?? "Fornecedor",
            bs.IsDefault,
            bs.IsActive,
            bs.Notes
        )).ToList();

        return Ok(new ProductBrandAdminDto(
            b.Id,
            b.Name,
            b.Code,
            b.NormalizedName,
            b.ManufacturerName,
            b.Segment,
            b.DefaultSupplierId,
            b.DefaultSupplier?.Name,
            b.DefaultWarrantyMonths,
            b.SuggestedMarkupPercent,
            b.RepresentativeName,
            b.RepresentativePhone,
            b.RepresentativeEmail,
            b.Notes,
            b.IsActive,
            b.Version,
            usageCount,
            suppliers,
            b.CreatedAt,
            b.UpdatedAt
        ));
    }

    [HttpPost("brands")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> CreateBrand([FromBody] CreateProductBrandRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome da marca é obrigatório." });

        var normalizedName = MasterDataNormalizer.Normalize(request.Name);

        var exists = await _db.ProductBrands.AnyAsync(b => b.TenantId == tenantId && b.NormalizedName == normalizedName && b.DeletedAt == null, cancellationToken);
        if (exists)
            return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = $"Já existe uma marca com o nome '{request.Name}' neste tenant." });

        // Validação de DefaultSupplierId se informado
        if (request.DefaultSupplierId.HasValue)
        {
            var supplierExists = await _db.Suppliers.AnyAsync(s => s.TenantId == tenantId && s.Id == request.DefaultSupplierId.Value && s.DeletedAt == null, cancellationToken);
            if (!supplierExists)
                return BadRequest(new { code = "VALIDATION_ERROR", message = "Fornecedor padrão selecionado não foi encontrado." });
        }

        var brand = new ProductBrand
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name.Trim(),
            Code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim(),
            NormalizedName = normalizedName,
            ManufacturerName = string.IsNullOrWhiteSpace(request.ManufacturerName) ? null : request.ManufacturerName.Trim(),
            Segment = string.IsNullOrWhiteSpace(request.Segment) ? null : request.Segment.Trim(),
            DefaultSupplierId = request.DefaultSupplierId,
            DefaultWarrantyMonths = request.DefaultWarrantyMonths,
            SuggestedMarkupPercent = request.SuggestedMarkupPercent,
            RepresentativeName = string.IsNullOrWhiteSpace(request.RepresentativeName) ? null : request.RepresentativeName.Trim(),
            RepresentativePhone = string.IsNullOrWhiteSpace(request.RepresentativePhone) ? null : request.RepresentativePhone.Trim(),
            RepresentativeEmail = string.IsNullOrWhiteSpace(request.RepresentativeEmail) ? null : request.RepresentativeEmail.Trim(),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            IsActive = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        if (request.Suppliers != null && request.Suppliers.Count > 0)
        {
            foreach (var sup in request.Suppliers)
            {
                brand.BrandSuppliers.Add(new ProductBrandSupplier
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    BrandId = brand.Id,
                    SupplierId = sup.SupplierId,
                    IsDefault = sup.IsDefault || (brand.DefaultSupplierId == sup.SupplierId),
                    IsActive = sup.IsActive,
                    Notes = sup.Notes,
                    CreatedAt = DateTimeOffset.UtcNow,
                    CreatedBy = userId,
                    UpdatedAt = DateTimeOffset.UtcNow,
                    UpdatedBy = userId
                });
            }
        }

        _db.ProductBrands.Add(brand);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_brand.created", "ProductBrand", brand.Id, userId,
            after: new { brand.Id, brand.Name, brand.Code, brand.ManufacturerName, brand.DefaultSupplierId }, cancellationToken: cancellationToken);

        string? defaultSupplierName = null;
        if (brand.DefaultSupplierId.HasValue)
        {
            defaultSupplierName = await _db.Suppliers.Where(s => s.Id == brand.DefaultSupplierId.Value).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken);
        }

        return CreatedAtAction(nameof(GetBrandById), new { id = brand.Id },
            new ProductBrandLookupDto(
                brand.Id,
                brand.Name,
                brand.Code,
                brand.DefaultSupplierId,
                defaultSupplierName,
                brand.Segment,
                brand.DefaultWarrantyMonths,
                brand.SuggestedMarkupPercent,
                brand.IsActive,
                brand.Version
            ));
    }

    [HttpPut("brands/{id:guid}")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> UpdateBrand(Guid id, [FromBody] UpdateProductBrandRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var brand = await _db.ProductBrands
            .Include(b => b.BrandSuppliers.Where(bs => bs.DeletedAt == null))
            .FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId && b.DeletedAt == null, cancellationToken);
        if (brand == null) return NotFound(new { code = "NOT_FOUND", message = "Marca não encontrada." });

        if (request.Version != 0 && brand.Version != request.Version)
        {
            return Conflict(new {
                code = "CONCURRENCY_CONFLICT",
                message = "A marca foi modificada por outro usuário. Recarregue os dados mais recentes.",
                currentVersion = brand.Version,
                providedVersion = request.Version
            });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome da marca é obrigatório." });

        var normalizedName = MasterDataNormalizer.Normalize(request.Name);
        var exists = await _db.ProductBrands.AnyAsync(b => b.TenantId == tenantId && b.Id != id && b.NormalizedName == normalizedName && b.DeletedAt == null, cancellationToken);
        if (exists)
            return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = $"Já existe outra marca com o nome '{request.Name}' neste tenant." });

        if (request.DefaultSupplierId.HasValue)
        {
            var supplierExists = await _db.Suppliers.AnyAsync(s => s.TenantId == tenantId && s.Id == request.DefaultSupplierId.Value && s.DeletedAt == null, cancellationToken);
            if (!supplierExists)
                return BadRequest(new { code = "VALIDATION_ERROR", message = "Fornecedor padrão selecionado não foi encontrado." });
        }

        var before = new { brand.Name, brand.Code, brand.ManufacturerName, brand.DefaultSupplierId, brand.IsActive, brand.Version };

        brand.Name = request.Name.Trim();
        brand.Code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim();
        brand.NormalizedName = normalizedName;
        brand.ManufacturerName = string.IsNullOrWhiteSpace(request.ManufacturerName) ? null : request.ManufacturerName.Trim();
        brand.Segment = string.IsNullOrWhiteSpace(request.Segment) ? null : request.Segment.Trim();
        brand.DefaultSupplierId = request.DefaultSupplierId;
        brand.DefaultWarrantyMonths = request.DefaultWarrantyMonths;
        brand.SuggestedMarkupPercent = request.SuggestedMarkupPercent;
        brand.RepresentativeName = string.IsNullOrWhiteSpace(request.RepresentativeName) ? null : request.RepresentativeName.Trim();
        brand.RepresentativePhone = string.IsNullOrWhiteSpace(request.RepresentativePhone) ? null : request.RepresentativePhone.Trim();
        brand.RepresentativeEmail = string.IsNullOrWhiteSpace(request.RepresentativeEmail) ? null : request.RepresentativeEmail.Trim();
        brand.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        brand.IsActive = request.IsActive;
        brand.Version += 1;
        brand.UpdatedAt = DateTimeOffset.UtcNow;
        brand.UpdatedBy = userId;

        // Atualizar lista de fornecedores homologados se fornecida
        if (request.Suppliers != null)
        {
            // Remover fornecedores que não estão no request
            var incomingSupplierIds = request.Suppliers.Select(s => s.SupplierId).ToHashSet();
            foreach (var existing in brand.BrandSuppliers.ToList())
            {
                if (!incomingSupplierIds.Contains(existing.SupplierId))
                {
                    existing.DeletedAt = DateTimeOffset.UtcNow;
                    existing.UpdatedBy = userId;
                }
            }

            // Atualizar existentes ou inserir novos
            foreach (var supReq in request.Suppliers)
            {
                var existing = brand.BrandSuppliers.FirstOrDefault(bs => bs.SupplierId == supReq.SupplierId && bs.DeletedAt == null);
                if (existing != null)
                {
                    existing.IsDefault = supReq.IsDefault || (brand.DefaultSupplierId == supReq.SupplierId);
                    existing.IsActive = supReq.IsActive;
                    existing.Notes = supReq.Notes;
                    existing.UpdatedAt = DateTimeOffset.UtcNow;
                    existing.UpdatedBy = userId;
                }
                else
                {
                    brand.BrandSuppliers.Add(new ProductBrandSupplier
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        BrandId = brand.Id,
                        SupplierId = supReq.SupplierId,
                        IsDefault = supReq.IsDefault || (brand.DefaultSupplierId == supReq.SupplierId),
                        IsActive = supReq.IsActive,
                        Notes = supReq.Notes,
                        CreatedAt = DateTimeOffset.UtcNow,
                        CreatedBy = userId,
                        UpdatedAt = DateTimeOffset.UtcNow,
                        UpdatedBy = userId
                    });
                }
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_brand.updated", "ProductBrand", brand.Id, userId,
            before: before,
            after: new { brand.Name, brand.Code, brand.ManufacturerName, brand.DefaultSupplierId, brand.IsActive, brand.Version },
            cancellationToken: cancellationToken);

        string? defaultSupplierName = null;
        if (brand.DefaultSupplierId.HasValue)
        {
            defaultSupplierName = await _db.Suppliers.Where(s => s.Id == brand.DefaultSupplierId.Value).Select(s => s.Name).FirstOrDefaultAsync(cancellationToken);
        }

        return Ok(new ProductBrandLookupDto(
            brand.Id,
            brand.Name,
            brand.Code,
            brand.DefaultSupplierId,
            defaultSupplierName,
            brand.Segment,
            brand.DefaultWarrantyMonths,
            brand.SuggestedMarkupPercent,
            brand.IsActive,
            brand.Version
        ));
    }

    [HttpDelete("brands/{id:guid}")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> DeleteBrand(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var brand = await _db.ProductBrands.FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId && b.DeletedAt == null, cancellationToken);
        if (brand == null) return NotFound(new { code = "NOT_FOUND", message = "Marca não encontrada." });

        var usageInProducts = await _db.Products.AnyAsync(p => p.TenantId == tenantId && p.BrandId == id && p.DeletedAt == null, cancellationToken);
        var usageInModels = await _db.ProductModels.AnyAsync(m => m.TenantId == tenantId && m.BrandId == id && m.DeletedAt == null, cancellationToken);

        if (usageInProducts || usageInModels)
        {
            return Conflict(new {
                code = "MASTER_DATA_IN_USE",
                message = "Esta marca está vinculada a produtos ou modelos cadastrados. Inative este cadastro em vez de excluí-lo."
            });
        }

        brand.DeletedAt = DateTimeOffset.UtcNow;
        brand.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_brand.deleted", "ProductBrand", brand.Id, userId,
            before: new { brand.Name, brand.Code }, cancellationToken: cancellationToken);

        return NoContent();
    }

    #endregion

    #region Models (Item 4)

    [HttpGet("models")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> GetModels(
        [FromQuery] Guid? brandId = null,
        [FromQuery] string? q = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.ProductModels.AsNoTracking().Include(m => m.Brand).Where(m => m.TenantId == tenantId && m.DeletedAt == null);

        if (brandId.HasValue)
            query = query.Where(m => m.BrandId == brandId.Value);

        if (isActive.HasValue)
            query = query.Where(m => m.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToUpperInvariant();
            query = query.Where(m => m.NormalizedCode.Contains(search) || m.Name.ToUpper().Contains(search));
        }

        var total = await query.CountAsync(cancellationToken);
        var models = await query
            .OrderBy(m => m.Name)
            .Skip((Math.Max(1, page) - 1) * pageSize)
            .Take(Math.Clamp(pageSize, 1, 100))
            .ToListAsync(cancellationToken);

        var modelIds = models.Select(m => m.Id).ToList();
        var usageCounts = await _db.Products
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.ModelId.HasValue && modelIds.Contains(p.ModelId.Value) && p.DeletedAt == null)
            .GroupBy(p => p.ModelId!.Value)
            .Select(g => new { ModelId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ModelId, x => x.Count, cancellationToken);

        var items = models.Select(m => new ProductModelAdminDto(
            m.Id,
            m.BrandId,
            m.Brand != null ? m.Brand.Name : string.Empty,
            m.Name,
            m.Code,
            m.NormalizedCode,
            m.Description,
            m.IsActive,
            m.Version,
            usageCounts.GetValueOrDefault(m.Id, 0),
            m.CreatedAt,
            m.UpdatedAt
        )).ToList();

        return Ok(new { items, total, page, pageSize });
    }

    [HttpGet("models/{id:guid}")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> GetModelById(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var m = await _db.ProductModels.AsNoTracking().Include(x => x.Brand).FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (m == null) return NotFound(new { code = "NOT_FOUND", message = "Modelo não encontrado." });

        var usageCount = await _db.Products.CountAsync(p => p.TenantId == tenantId && p.ModelId == id && p.DeletedAt == null, cancellationToken);

        return Ok(new ProductModelAdminDto(m.Id, m.BrandId, m.Brand != null ? m.Brand.Name : string.Empty, m.Name, m.Code, m.NormalizedCode, m.Description, m.IsActive, m.Version, usageCount, m.CreatedAt, m.UpdatedAt));
    }

    [HttpPost("models")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> CreateModel([FromBody] CreateProductModelRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (request.BrandId == Guid.Empty)
            return BadRequest(new { code = "VALIDATION_ERROR", message = "A marca é obrigatória para o cadastro do modelo." });

        var brand = await _db.ProductBrands.FirstOrDefaultAsync(b => b.Id == request.BrandId && b.TenantId == tenantId && b.DeletedAt == null, cancellationToken);
        if (brand == null)
            return NotFound(new { code = "NOT_FOUND", message = "Marca informada não encontrada no tenant atual." });

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Code))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "Nome e código do modelo são obrigatórios." });

        var normalizedCode = MasterDataNormalizer.Normalize(request.Code);

        var exists = await _db.ProductModels.AnyAsync(m => m.TenantId == tenantId && m.BrandId == request.BrandId && m.NormalizedCode == normalizedCode && m.DeletedAt == null, cancellationToken);
        if (exists)
            return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = $"Já existe um modelo com o código '{request.Code}' para a marca selecionada." });

        var model = new ProductModel
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BrandId = request.BrandId,
            Name = request.Name.Trim(),
            Code = request.Code.Trim(),
            NormalizedCode = normalizedCode,
            Description = request.Description?.Trim(),
            IsActive = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _db.ProductModels.Add(model);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_model.created", "ProductModel", model.Id, userId,
            after: new { model.Id, model.BrandId, model.Name, model.Code }, cancellationToken: cancellationToken);

        return CreatedAtAction(nameof(GetModelById), new { id = model.Id },
            new ProductModelLookupDto(model.Id, model.BrandId, model.Name, model.Code, model.IsActive, model.Version));
    }

    [HttpPut("models/{id:guid}")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> UpdateModel(Guid id, [FromBody] UpdateProductModelRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var model = await _db.ProductModels.FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId && m.DeletedAt == null, cancellationToken);
        if (model == null) return NotFound(new { code = "NOT_FOUND", message = "Modelo não encontrado." });

        if (request.Version != 0 && model.Version != request.Version)
        {
            return Conflict(new {
                code = "CONCURRENCY_CONFLICT",
                message = "O modelo foi modificado por outro usuário. Recarregue os dados mais recentes.",
                currentVersion = model.Version,
                providedVersion = request.Version
            });
        }

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Code))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "Nome e código do modelo são obrigatórios." });

        var normalizedCode = MasterDataNormalizer.Normalize(request.Code);

        var exists = await _db.ProductModels.AnyAsync(m => m.TenantId == tenantId && m.BrandId == model.BrandId && m.Id != id && m.NormalizedCode == normalizedCode && m.DeletedAt == null, cancellationToken);
        if (exists)
            return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = $"Já existe outro modelo com o código '{request.Code}' para a mesma marca." });

        var before = new { model.Name, model.Code, model.IsActive, model.Version };

        model.Name = request.Name.Trim();
        model.Code = request.Code.Trim();
        model.NormalizedCode = normalizedCode;
        model.Description = request.Description?.Trim();
        model.IsActive = request.IsActive;
        model.Version += 1;
        model.UpdatedAt = DateTimeOffset.UtcNow;
        model.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_model.updated", "ProductModel", model.Id, userId,
            before: before,
            after: new { model.Name, model.Code, model.IsActive, model.Version },
            cancellationToken: cancellationToken);

        return Ok(new ProductModelLookupDto(model.Id, model.BrandId, model.Name, model.Code, model.IsActive, model.Version));
    }

    [HttpDelete("models/{id:guid}")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> DeleteModel(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var model = await _db.ProductModels.FirstOrDefaultAsync(m => m.Id == id && m.TenantId == tenantId && m.DeletedAt == null, cancellationToken);
        if (model == null) return NotFound(new { code = "NOT_FOUND", message = "Modelo não encontrado." });

        var usageInProducts = await _db.Products.AnyAsync(p => p.TenantId == tenantId && p.ModelId == id && p.DeletedAt == null, cancellationToken);
        if (usageInProducts)
        {
            return Conflict(new {
                code = "MASTER_DATA_IN_USE",
                message = "Este modelo está vinculado a produtos cadastrados. Inative este cadastro em vez de excluí-lo."
            });
        }

        model.DeletedAt = DateTimeOffset.UtcNow;
        model.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_model.deleted", "ProductModel", model.Id, userId,
            before: new { model.Name, model.Code }, cancellationToken: cancellationToken);

        return NoContent();
    }

    #endregion

    #region Taxonomy (Item 5)

    [HttpGet("categories/tree")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> GetCategoryTree(
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.ProductCategories.AsNoTracking().Where(c => c.TenantId == tenantId && c.DeletedAt == null);

        if (activeOnly)
            query = query.Where(c => c.IsActive);

        var allNodes = await query.OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync(cancellationToken);

        var nodeIds = allNodes.Select(c => c.Id).ToList();
        var usageCounts = await _db.Products
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.CategoryId.HasValue && nodeIds.Contains(p.CategoryId.Value) && p.DeletedAt == null)
            .GroupBy(p => p.CategoryId!.Value)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);

        ProductCategoryNodeDto BuildTree(ProductCategory entity)
        {
            var children = allNodes
                .Where(c => c.ParentId == entity.Id)
                .Select(BuildTree)
                .ToList();

            return new ProductCategoryNodeDto(
                entity.Id,
                entity.Name,
                entity.Code,
                entity.NodeType,
                entity.ParentId,
                entity.SortOrder,
                entity.IsActive,
                entity.Version,
                usageCounts.GetValueOrDefault(entity.Id, 0),
                entity.CreatedAt,
                entity.UpdatedAt,
                children
            );
        }

        var roots = allNodes.Where(c => c.ParentId == null).Select(BuildTree).ToList();
        return Ok(roots);
    }

    [HttpPost("categories")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> CreateCategory([FromBody] CreateProductCategoryRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome da categoria é obrigatório." });

        var nodeType = request.NodeType?.ToUpperInvariant() ?? "CATEGORY";
        if (nodeType != "GROUP" && nodeType != "CATEGORY" && nodeType != "SUBGROUP")
            return BadRequest(new { code = "VALIDATION_ERROR", message = "NodeType inválido. Deve ser GROUP, CATEGORY ou SUBGROUP." });

        ProductCategory? parent = null;
        if (request.ParentId.HasValue)
        {
            parent = await _db.ProductCategories.FirstOrDefaultAsync(c => c.Id == request.ParentId.Value && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);
            if (parent == null)
                return NotFound(new { code = "NOT_FOUND", message = "Nó pai não encontrado neste tenant." });
        }

        // Validações semânticas da camada de aplicação antes do trigger PostgreSQL
        if (nodeType == "GROUP")
        {
            if (request.ParentId.HasValue)
                return BadRequest(new { code = "INVALID_TAXONOMY_PARENT", message = "Nós do tipo GROUP são raízes e não podem ter nó pai." });
        }
        else if (nodeType == "CATEGORY")
        {
            if (!request.ParentId.HasValue || parent?.NodeType != "GROUP")
                return BadRequest(new { code = "INVALID_TAXONOMY_PARENT", message = "Nós do tipo CATEGORY devem possuir obrigatoriamente um nó pai do tipo GROUP." });
        }
        else if (nodeType == "SUBGROUP")
        {
            if (!request.ParentId.HasValue || parent?.NodeType != "CATEGORY")
                return BadRequest(new { code = "INVALID_TAXONOMY_PARENT", message = "Nós do tipo SUBGROUP devem possuir obrigatoriamente um nó pai do tipo CATEGORY." });
        }

        var normalizedName = MasterDataNormalizer.Normalize(request.Name);

        // Validar unicidade entre irmãos
        var siblingDuplicate = await _db.ProductCategories.AnyAsync(c =>
            c.TenantId == tenantId &&
            c.ParentId == request.ParentId &&
            c.NormalizedName == normalizedName &&
            c.DeletedAt == null, cancellationToken);

        if (siblingDuplicate)
            return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = $"Já existe um nó com o nome '{request.Name}' neste mesmo nível de hierarquia." });

        var category = new ProductCategory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name.Trim(),
            Code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim(),
            NormalizedName = normalizedName,
            NodeType = nodeType,
            ParentId = request.ParentId,
            SortOrder = request.SortOrder,
            IsActive = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _db.ProductCategories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_category.created", "ProductCategory", category.Id, userId,
            after: new { category.Id, category.Name, category.NodeType, category.ParentId }, cancellationToken: cancellationToken);

        return Ok(new ProductCategoryLookupDto(category.Id, category.Name, category.Code, category.NodeType, category.ParentId, category.IsActive, category.Version));
    }

    [HttpPut("categories/{id:guid}")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> UpdateCategory(Guid id, [FromBody] UpdateProductCategoryRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var category = await _db.ProductCategories.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);
        if (category == null) return NotFound(new { code = "NOT_FOUND", message = "Categoria não encontrada." });

        if (request.Version != 0 && category.Version != request.Version)
        {
            return Conflict(new {
                code = "CONCURRENCY_CONFLICT",
                message = "A categoria foi modificada por outro usuário. Recarregue os dados mais recentes.",
                currentVersion = category.Version,
                providedVersion = request.Version
            });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome da categoria é obrigatório." });

        var normalizedName = MasterDataNormalizer.Normalize(request.Name);

        var siblingDuplicate = await _db.ProductCategories.AnyAsync(c =>
            c.TenantId == tenantId &&
            c.Id != id &&
            c.ParentId == category.ParentId &&
            c.NormalizedName == normalizedName &&
            c.DeletedAt == null, cancellationToken);

        if (siblingDuplicate)
            return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = $"Já existe outro nó com o nome '{request.Name}' neste mesmo nível de hierarquia." });

        var before = new { category.Name, category.Code, category.SortOrder, category.IsActive, category.Version };

        category.Name = request.Name.Trim();
        category.Code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim();
        category.NormalizedName = normalizedName;
        category.SortOrder = request.SortOrder;
        category.IsActive = request.IsActive;
        category.Version += 1;
        category.UpdatedAt = DateTimeOffset.UtcNow;
        category.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_category.updated", "ProductCategory", category.Id, userId,
            before: before,
            after: new { category.Name, category.Code, category.SortOrder, category.IsActive, category.Version },
            cancellationToken: cancellationToken);

        return Ok(new ProductCategoryLookupDto(category.Id, category.Name, category.Code, category.NodeType, category.ParentId, category.IsActive, category.Version));
    }

    [HttpDelete("categories/{id:guid}")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var category = await _db.ProductCategories.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);
        if (category == null) return NotFound(new { code = "NOT_FOUND", message = "Categoria não encontrada." });

        var hasChildren = await _db.ProductCategories.AnyAsync(c => c.TenantId == tenantId && c.ParentId == id && c.DeletedAt == null, cancellationToken);
        var hasProducts = await _db.Products.AnyAsync(p => p.TenantId == tenantId && p.CategoryId == id && p.DeletedAt == null, cancellationToken);

        if (hasChildren || hasProducts)
        {
            return Conflict(new {
                code = "MASTER_DATA_IN_USE",
                message = "Esta categoria possui sub-elementos ou produtos vinculados. Inative o cadastro em vez de excluí-lo."
            });
        }

        category.DeletedAt = DateTimeOffset.UtcNow;
        category.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_category.deleted", "ProductCategory", category.Id, userId,
            before: new { category.Name, category.NodeType }, cancellationToken: cancellationToken);

        return NoContent();
    }

    #endregion

    #region Collections (Item 7)

    [HttpGet("collections")]
    [RequirePermission(Permissions.Products.View)]
    public async Task<IActionResult> GetCollections(
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var query = _db.ProductCollections.AsNoTracking().Where(c => c.TenantId == tenantId && c.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var search = q.Trim().ToLowerInvariant();
            query = query.Where(c => c.Name.ToLower().Contains(search));
        }

        var total = await query.CountAsync(cancellationToken);
        var collections = await query
            .OrderBy(c => c.Name)
            .Skip((Math.Max(1, page) - 1) * pageSize)
            .Take(Math.Clamp(pageSize, 1, 100))
            .ToListAsync(cancellationToken);

        var collectionIds = collections.Select(c => c.Id).ToList();
        var usageCounts = await _db.Products
            .AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.CollectionId.HasValue && collectionIds.Contains(p.CollectionId.Value) && p.DeletedAt == null)
            .GroupBy(p => p.CollectionId!.Value)
            .Select(g => new { CollectionId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CollectionId, x => x.Count, cancellationToken);

        var items = collections.Select(c => new ProductCollectionAdminDto(
            c.Id,
            c.Name,
            usageCounts.GetValueOrDefault(c.Id, 0),
            c.CreatedAt,
            c.UpdatedAt
        )).ToList();

        return Ok(new { items, total, page, pageSize });
    }

    [HttpPost("collections")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> CreateCollection([FromBody] CreateProductCollectionRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome da coleção é obrigatório." });

        var name = request.Name.Trim();
        var exists = await _db.ProductCollections.AnyAsync(c => c.TenantId == tenantId && c.Name.ToLower() == name.ToLower() && c.DeletedAt == null, cancellationToken);
        if (exists)
            return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = $"Já existe uma coleção com o nome '{request.Name}' neste tenant." });

        var col = new ProductCollection
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = name,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _db.ProductCollections.Add(col);
        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_collection.created", "ProductCollection", col.Id, userId,
            after: new { col.Id, col.Name }, cancellationToken: cancellationToken);

        return Ok(new ProductCollectionLookupDto(col.Id, col.Name));
    }

    [HttpPut("collections/{id:guid}")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> UpdateCollection(Guid id, [FromBody] UpdateProductCollectionRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var col = await _db.ProductCollections.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);
        if (col == null) return NotFound(new { code = "NOT_FOUND", message = "Coleção não encontrada." });

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome da coleção é obrigatório." });

        var name = request.Name.Trim();
        var exists = await _db.ProductCollections.AnyAsync(c => c.TenantId == tenantId && c.Id != id && c.Name.ToLower() == name.ToLower() && c.DeletedAt == null, cancellationToken);
        if (exists)
            return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = $"Já existe outra coleção com o nome '{request.Name}' neste tenant." });

        col.Name = name;
        col.UpdatedAt = DateTimeOffset.UtcNow;
        col.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_collection.updated", "ProductCollection", col.Id, userId,
            after: new { col.Name }, cancellationToken: cancellationToken);

        return Ok(new ProductCollectionLookupDto(col.Id, col.Name));
    }

    [HttpDelete("collections/{id:guid}")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> DeleteCollection(Guid id, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        var col = await _db.ProductCollections.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);
        if (col == null) return NotFound(new { code = "NOT_FOUND", message = "Coleção não encontrada." });

        var inUse = await _db.Products.AnyAsync(p => p.TenantId == tenantId && p.CollectionId == id && p.DeletedAt == null, cancellationToken);
        if (inUse)
        {
            return Conflict(new {
                code = "MASTER_DATA_IN_USE",
                message = "Esta coleção está vinculada a produtos cadastrados. Não é possível excluí-la."
            });
        }

        col.DeletedAt = DateTimeOffset.UtcNow;
        col.UpdatedBy = userId;

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(tenantId, "product_collection.deleted", "ProductCollection", col.Id, userId,
            before: new { col.Name }, cancellationToken: cancellationToken);

        return NoContent();
    }

    #endregion

    #region Frame Attributes CRUD (Item 8)

    [HttpPost("frame-materials")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> CreateFrameMaterial([FromBody] CreateFrameMaterialRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome do material é obrigatório." });

        var normalized = MasterDataNormalizer.Normalize(request.Name);
        var exists = await _db.FrameMaterials.AnyAsync(x => x.TenantId == tenantId && x.NormalizedName == normalized && x.DeletedAt == null, cancellationToken);
        if (exists) return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = "Material já cadastrado neste tenant." });

        var entity = new FrameMaterial
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name.Trim(),
            Code = request.Code?.Trim(),
            NormalizedName = normalized,
            IsActive = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _db.FrameMaterials.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new FrameMaterialDto(entity.Id, entity.Name, entity.Code, entity.IsActive, entity.Version));
    }

    [HttpPost("catalog-colors")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> CreateCatalogColor([FromBody] CreateCatalogColorRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome da cor é obrigatório." });

        var normalized = MasterDataNormalizer.Normalize(request.Name);
        var exists = await _db.CatalogColors.AnyAsync(x => x.TenantId == tenantId && x.NormalizedName == normalized && x.DeletedAt == null, cancellationToken);
        if (exists) return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = "Cor já cadastrada neste tenant." });

        var entity = new CatalogColor
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name.Trim(),
            HexCode = request.HexCode?.Trim(),
            NormalizedName = normalized,
            IsActive = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _db.CatalogColors.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new CatalogColorDto(entity.Id, entity.Name, entity.HexCode, entity.IsActive, entity.Version));
    }

    [HttpPost("frame-shapes")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> CreateFrameShape([FromBody] CreateFrameShapeRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O formato da armação é obrigatório." });

        var normalized = MasterDataNormalizer.Normalize(request.Name);
        var exists = await _db.FrameShapes.AnyAsync(x => x.TenantId == tenantId && x.NormalizedName == normalized && x.DeletedAt == null, cancellationToken);
        if (exists) return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = "Formato de armação já cadastrado neste tenant." });

        var entity = new FrameShape
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name.Trim(),
            Code = request.Code?.Trim(),
            NormalizedName = normalized,
            IsActive = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _db.FrameShapes.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new FrameShapeDto(entity.Id, entity.Name, entity.Code, entity.IsActive, entity.Version));
    }

    #endregion

    #region Lens Catalog CRUD (Item 9)

    [HttpPost("lens-manufacturers")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> CreateLensManufacturer([FromBody] CreateLensManufacturerRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome do fabricante é obrigatório." });

        var normalized = MasterDataNormalizer.Normalize(request.Name);
        var exists = await _db.LensManufacturers.AnyAsync(x => x.TenantId == tenantId && x.NormalizedName == normalized && x.DeletedAt == null, cancellationToken);
        if (exists) return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = "Fabricante de lentes já cadastrado neste tenant." });

        var entity = new LensManufacturer
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name.Trim(),
            Code = request.Code?.Trim(),
            NormalizedName = normalized,
            IsActive = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _db.LensManufacturers.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new LensManufacturerDto(entity.Id, entity.Name, entity.Code, entity.IsActive, entity.Version));
    }

    [HttpPost("lens-lines")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> CreateLensLine([FromBody] CreateLensLineRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (request.ManufacturerId == Guid.Empty)
            return BadRequest(new { code = "VALIDATION_ERROR", message = "Fabricante é obrigatório para cadastrar a linha de lentes." });

        var mfg = await _db.LensManufacturers.FirstOrDefaultAsync(x => x.Id == request.ManufacturerId && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
        if (mfg == null)
            return NotFound(new { code = "NOT_FOUND", message = "Fabricante informado não encontrado." });

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome da linha é obrigatório." });

        var normalized = MasterDataNormalizer.Normalize(request.Name);
        var exists = await _db.LensLines.AnyAsync(x => x.TenantId == tenantId && x.ManufacturerId == request.ManufacturerId && x.NormalizedName == normalized && x.DeletedAt == null, cancellationToken);
        if (exists) return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = "Linha já cadastrada para este fabricante." });

        var entity = new LensLine
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ManufacturerId = request.ManufacturerId,
            Name = request.Name.Trim(),
            Code = request.Code?.Trim(),
            NormalizedName = normalized,
            IsActive = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _db.LensLines.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new LensLineDto(entity.Id, entity.ManufacturerId, mfg.Name, entity.Name, entity.Code, entity.IsActive, entity.Version));
    }

    [HttpPost("lens-treatments")]
    [RequirePermission(Permissions.Products.CategoriesManage)]
    public async Task<IActionResult> CreateLensTreatment([FromBody] CreateLensTreatmentRequest request, CancellationToken cancellationToken)
    {
        var tenantId = TenantUserResolver.GetTenantId(User, Request.Headers);
        var userId = TenantUserResolver.GetUserId(User);

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "O nome do tratamento é obrigatório." });

        var cat = request.Category?.Trim().ToUpperInvariant() ?? "ANTI_REFLECTIVE";
        var allowedCats = new[] { "ANTI_REFLECTIVE", "BLUE_FILTER", "PHOTOSENSITIVE", "POLARIZED", "UV_PROTECTION", "TINTING" };
        if (!allowedCats.Contains(cat))
            return BadRequest(new { code = "VALIDATION_ERROR", message = "Categoria de tratamento inválida." });

        var normalized = MasterDataNormalizer.Normalize(request.Name);
        var exists = await _db.LensTreatments.AnyAsync(x => x.TenantId == tenantId && x.NormalizedName == normalized && x.DeletedAt == null, cancellationToken);
        if (exists) return Conflict(new { code = "MASTER_DATA_ALREADY_EXISTS", message = "Tratamento já cadastrado neste tenant." });

        var entity = new LensTreatment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name.Trim(),
            Category = cat,
            NormalizedName = normalized,
            IsActive = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedAt = DateTimeOffset.UtcNow,
            UpdatedBy = userId
        };

        _db.LensTreatments.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new LensTreatmentDto(entity.Id, entity.Name, entity.Category, entity.IsActive, entity.Version));
    }

    #endregion
}
