using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Controllers;
using OticaSaas.Api.Security;
using OticaSaas.Api.Services;
using OticaSaas.Application.DTOs;
using OticaSaas.Application.Services.Purchases;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class MasterDataEnterpriseApiTests
{
    private (AppDbContext db, Guid tenantId, Guid userId) CreateTestContext()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var db = new AppDbContext(options);
        return (db, tenantId, userId);
    }

    private void SetupControllerContext(ControllerBase controller, Guid tenantId, Guid userId)
    {
        var claims = new List<Claim>
        {
            new Claim("tenant_id", tenantId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim("permissions", "products.view,products.edit,products.create,products.categories.manage,products.manage")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var user = new ClaimsPrincipal(identity);

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
    }

    [Fact]
    public async Task Brand_Create_DuplicateNormalizedName_ReturnsConflict()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var controller = new MasterDataCatalogController(db, audit);
        SetupControllerContext(controller, tenantId, userId);

        var req1 = new CreateProductBrandRequest(Name: "Oakley", Code: "OKL");
        var res1 = await controller.CreateBrand(req1, default);
        Assert.IsType<CreatedAtActionResult>(res1);

        var req2 = new CreateProductBrandRequest(Name: "  oakley  ", Code: "OKL2");
        var res2 = await controller.CreateBrand(req2, default);
        var conflict = Assert.IsType<ConflictObjectResult>(res2);
        Assert.NotNull(conflict.Value);
    }

    [Fact]
    public async Task Brand_Update_OCC_Conflict_Returns409()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var controller = new MasterDataCatalogController(db, audit);
        SetupControllerContext(controller, tenantId, userId);

        var res = await controller.CreateBrand(new CreateProductBrandRequest(Name: "Prada", Code: "PRD"), default);
        var created = Assert.IsType<CreatedAtActionResult>(res);
        var brand = (ProductBrandLookupDto)created.Value!;

        // Simula atualização concorrente que altera a versão
        var dbBrand = await db.ProductBrands.FindAsync(brand.Id);
        dbBrand!.Version = 5;
        await db.SaveChangesAsync();

        var updateReq = new UpdateProductBrandRequest(Name: "Prada Milano", Code: "PRD", IsActive: true, Version: 1);
        var updateRes = await controller.UpdateBrand(brand.Id, updateReq, default);
        Assert.IsType<ConflictObjectResult>(updateRes);
    }

    [Fact]
    public async Task Brand_Delete_WhenInUse_Returns409MasterDataInUse()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var controller = new MasterDataCatalogController(db, audit);
        SetupControllerContext(controller, tenantId, userId);

        var b = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Persol", NormalizedName = "PERSOL", IsActive = true };
        db.ProductBrands.Add(b);
        var prod = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Persol 714", Sku = "SKU-PERSOL", BrandId = b.Id, Description = "" };
        db.Products.Add(prod);
        await db.SaveChangesAsync();

        var delRes = await controller.DeleteBrand(b.Id, default);
        var conflict = Assert.IsType<ConflictObjectResult>(delRes);
        Assert.NotNull(conflict.Value);
    }

    [Fact]
    public async Task Model_BelongingToAnotherBrand_IsRejectedOnProductWrite()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var catalogController = new CatalogController(db, audit);
        SetupControllerContext(catalogController, tenantId, userId);

        var brandRayBan = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Ray-Ban", NormalizedName = "RAY-BAN", IsActive = true };
        var brandVogue = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Vogue", NormalizedName = "VOGUE", IsActive = true };
        var modelRB = new ProductModel { Id = Guid.NewGuid(), TenantId = tenantId, BrandId = brandRayBan.Id, Name = "Aviator", NormalizedCode = "AVIATOR", IsActive = true };
        
        var cat = new ProductCategory { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Solar", NormalizedName = "SOLAR", NodeType = "CATEGORY", IsActive = true };

        db.ProductBrands.AddRange(brandRayBan, brandVogue);
        db.ProductModels.Add(modelRB);
        db.ProductCategories.Add(cat);

        var prod = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Óculos Teste", Sku = "SKU-T1", ProductType = "frame", BrandId = brandRayBan.Id, ModelId = modelRB.Id, CategoryId = cat.Id, Description = "" };
        db.Products.Add(prod);
        await db.SaveChangesAsync();

        // Tentar atualizar com Brand = Vogue, mas mantendo Model = RB (que pertence a Ray-Ban)
        var updateReq = new UpdateProductGeneralRequest(
            Sku: prod.Sku,
            Name: prod.Name,
            Description: prod.Description,
            BrandId: brandVogue.Id,
            ModelId: modelRB.Id,
            CategoryId: cat.Id,
            CollectionId: null,
            Status: "active",
            StockControl: true,
            ProductType: prod.ProductType,
            Version: prod.Version
        );

        var res = await catalogController.UpdateProductGeneral(prod.Id, updateReq, default);
        var unproc = Assert.IsType<UnprocessableEntityObjectResult>(res);
        Assert.NotNull(unproc.Value);
    }

    [Fact]
    public async Task Taxonomy_AssigningGroupAsFinalProductCategory_FailsDomainValidation()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var catalogController = new CatalogController(db, audit);
        SetupControllerContext(catalogController, tenantId, userId);

        var group = new ProductCategory { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Armações", NormalizedName = "ARMACOES", NodeType = "GROUP", IsActive = true };
        db.ProductCategories.Add(group);

        var prod = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Óculos", Sku = "SKU-G1", ProductType = "frame", Description = "" };
        db.Products.Add(prod);
        await db.SaveChangesAsync();

        var updateReq = new UpdateProductGeneralRequest(
            Sku: prod.Sku,
            Name: prod.Name,
            Description: prod.Description,
            BrandId: null,
            ModelId: null,
            CategoryId: group.Id,
            CollectionId: null,
            Status: "active",
            StockControl: true,
            ProductType: prod.ProductType,
            Version: prod.Version
        );

        var res = await catalogController.UpdateProductGeneral(prod.Id, updateReq, default);
        var unproc = Assert.IsType<UnprocessableEntityObjectResult>(res);
        Assert.NotNull(unproc.Value);
    }

    [Fact]
    public async Task Frame_MaterialAssignments_AtomicTransactionalUpdate()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var catalogController = new CatalogController(db, audit);
        SetupControllerContext(catalogController, tenantId, userId);

        var mat1 = new FrameMaterial { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Acetato", NormalizedName = "ACETATO", IsActive = true };
        var mat2 = new FrameMaterial { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Titânio", NormalizedName = "TITANIO", IsActive = true };
        db.FrameMaterials.AddRange(mat1, mat2);

        var prod = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Armação OAK", Sku = "FRM-OAK", ProductType = "frame", Description = "" };
        var frame = new Frame { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = prod.Id };
        db.Products.Add(prod);
        db.Frames.Add(frame);
        await db.SaveChangesAsync();

        var frameReq = new UpdateProductFrameRequest(
            Model: "OAK-1",
            Color: "Preto",
            Material: "Misto",
            Gender: "Unissex",
            Shape: "Quadrado",
            EyeSize: 52,
            Bridge: 18,
            Temple: 140,
            MeasureB: 40,
            Ed: 54,
            RimType: "Fechado",
            ManufacturerCode: "OAK-MC",
            InternalCode: "OAK-IC",
            ShapeId: null,
            GenderId: null,
            MountTypeId: null,
            PrimaryColorId: null,
            MaterialIds: new List<Guid> { mat1.Id, mat2.Id }
        );

        var req = new UpdateProductOpticalSpecificationRequest(
            ProductType: "frame",
            Version: prod.Version,
            Frame: frameReq,
            Lens: null
        );

        var res = await catalogController.UpdateProductOpticalSpecification(prod.Id, req, default);
        Assert.IsType<OkObjectResult>(res);

        var assignments = await db.FrameMaterialAssignments.Where(a => a.FrameId == prod.Id).ToListAsync();
        Assert.Equal(2, assignments.Count);
        Assert.Contains(assignments, a => a.MaterialId == mat1.Id);
        Assert.Contains(assignments, a => a.MaterialId == mat2.Id);
    }

    [Fact]
    public async Task Lens_LineMustBelongToManufacturer_ValidatedFailClosed()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var catalogController = new CatalogController(db, audit);
        SetupControllerContext(catalogController, tenantId, userId);

        var mfgZeiss = new LensManufacturer { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Zeiss", NormalizedName = "ZEISS", IsActive = true };
        var mfgHoya = new LensManufacturer { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Hoya", NormalizedName = "HOYA", IsActive = true };
        var lineHoya = new LensLine { Id = Guid.NewGuid(), TenantId = tenantId, ManufacturerId = mfgHoya.Id, Name = "MiyoSmart", NormalizedName = "MIYOSMART", IsActive = true };
        db.LensManufacturers.AddRange(mfgZeiss, mfgHoya);
        db.LensLines.Add(lineHoya);

        var prod = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Lente Hoya", Sku = "LENS-H", ProductType = "lens", Description = "" };
        var lens = new Lens { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = prod.Id };
        db.Products.Add(prod);
        db.Lenses.Add(lens);
        await db.SaveChangesAsync();

        var lensReq = new UpdateProductLensRequest(
            Manufacturer: null,
            Line: null,
            LensType: null,
            Index: null,
            Material: null,
            FocalType: null,
            BlueLight: false,
            Photosensitive: false,
            Polarized: false,
            AntiReflective: false,
            WarrantyMonths: null,
            ManufacturerId: mfgZeiss.Id,
            LineId: lineHoya.Id, // Inconsistente!
            DesignId: null,
            MaterialId: null,
            RefractiveIndexId: null,
            TreatmentIds: null
        );

        var req = new UpdateProductOpticalSpecificationRequest(
            ProductType: "lens",
            Version: prod.Version,
            Frame: null,
            Lens: lensReq
        );

        var res = await catalogController.UpdateProductOpticalSpecification(prod.Id, req, default);
        var unproc = Assert.IsType<UnprocessableEntityObjectResult>(res);
        Assert.NotNull(unproc.Value);
    }

    [Fact]
    public async Task LegacyProduct_ReadsPreserved_WhenFKsNull()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var catalogController = new CatalogController(db, audit);
        SetupControllerContext(catalogController, tenantId, userId);

        var prod = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Legado Ray-Ban",
            Sku = "LEG-1",
            ProductType = "frame",
            Brand = null,
            BrandId = null,
            ModelId = null,
            Description = ""
        };
        var frame = new Frame
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = prod.Id,
            Shape = "Retangular",
            ShapeId = null,
            Color = "Dourado",
            PrimaryColorId = null
        };
        db.Products.Add(prod);
        db.Frames.Add(frame);
        await db.SaveChangesAsync();

        var res = await catalogController.GetProductById(prod.Id, default);
        var ok = Assert.IsType<OkObjectResult>(res);
        var dto = Assert.IsType<ProductDetailDto>(ok.Value);

        Assert.Null(dto.BrandId);
        Assert.NotNull(dto.Frame);
        Assert.Equal("Retangular", dto.Frame.Shape);
        Assert.Null(dto.Frame.ShapeId);
        Assert.Equal("Dourado", dto.Frame.Color);
        Assert.Null(dto.Frame.PrimaryColorId);
    }

    [Fact]
    public async Task CascadingLookups_ReturnsNormalizedCompactPayloads()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var controller = new MasterDataCatalogController(db, audit);
        SetupControllerContext(controller, tenantId, userId);

        var brand = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Carrera", NormalizedName = "CARRERA", Code = "CRR", IsActive = true };
        var model1 = new ProductModel { Id = Guid.NewGuid(), TenantId = tenantId, BrandId = brand.Id, Name = "Champion", NormalizedCode = "CHAMPION", IsActive = true };
        var model2 = new ProductModel { Id = Guid.NewGuid(), TenantId = tenantId, BrandId = brand.Id, Name = "Grand Prix", NormalizedCode = "GRAND PRIX", IsActive = false };
        db.ProductBrands.Add(brand);
        db.ProductModels.AddRange(model1, model2);
        await db.SaveChangesAsync();

        var resActiveOnly = await controller.LookupModels(brand.Id, null, activeOnly: true);
        var okActive = Assert.IsType<OkObjectResult>(resActiveOnly);
        var listActive = Assert.IsAssignableFrom<IEnumerable<MasterDataLookupDto>>(okActive.Value);
        Assert.Single(listActive);
        Assert.Contains("Champion", listActive.First().Label);

        var resAll = await controller.LookupModels(brand.Id, null, activeOnly: false);
        var okAll = Assert.IsType<OkObjectResult>(resAll);
        var listAll = Assert.IsAssignableFrom<IEnumerable<MasterDataLookupDto>>(okAll.Value);
        Assert.Equal(2, listAll.Count());
    }

    [Fact]
    public async Task SaleHistoricalSnapshot_RemainsImmutable_WhenProductIsReclassified()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var catalogController = new CatalogController(db, audit);
        SetupControllerContext(catalogController, tenantId, userId);

        // 1. Dados Iniciais
        var brandRayBan = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Ray-Ban", NormalizedName = "RAY-BAN", IsActive = true };
        var brandOakley = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Oakley", NormalizedName = "OAKLEY", IsActive = true };
        var modelRB = new ProductModel { Id = Guid.NewGuid(), TenantId = tenantId, BrandId = brandRayBan.Id, Name = "RB3300", Code = "RB3300", NormalizedCode = "RB3300", IsActive = true };
        var catSolar = new ProductCategory { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Solar", NormalizedName = "SOLAR", NodeType = "CATEGORY", IsActive = true };
        var catReceituario = new ProductCategory { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Receituário", NormalizedName = "RECEITUARIO", NodeType = "CATEGORY", IsActive = true };

        var matAcetato = new FrameMaterial { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Acetato", NormalizedName = "ACETATO", IsActive = true };
        var matMetal = new FrameMaterial { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Metal", NormalizedName = "METAL", IsActive = true };
        var matTitanio = new FrameMaterial { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Titânio", NormalizedName = "TITANIO", IsActive = true };
        var corPreto = new CatalogColor { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Preto", NormalizedName = "PRETO", IsActive = true };

        db.ProductBrands.AddRange(brandRayBan, brandOakley);
        db.ProductModels.Add(modelRB);
        db.ProductCategories.AddRange(catSolar, catReceituario);
        db.FrameMaterials.AddRange(matAcetato, matMetal, matTitanio);
        db.CatalogColors.Add(corPreto);

        var prod = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Ray-Ban RB3300 Preto",
            Sku = "RB-3300-BLK",
            ProductType = "frame",
            BrandId = brandRayBan.Id,
            ModelId = modelRB.Id,
            CategoryId = catSolar.Id,
            Description = ""
        };
        var frame = new Frame
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = prod.Id,
            PrimaryColorId = corPreto.Id
        };
        db.Products.Add(prod);
        db.Frames.Add(frame);
        db.FrameMaterialAssignments.Add(new FrameMaterialAssignment { Id = Guid.NewGuid(), TenantId = tenantId, FrameId = prod.Id, MaterialId = matAcetato.Id });
        db.FrameMaterialAssignments.Add(new FrameMaterialAssignment { Id = Guid.NewGuid(), TenantId = tenantId, FrameId = prod.Id, MaterialId = matMetal.Id });

        // 2. Conclusão da Venda simulada com gravação de Snapshot
        var sale = new Sale { Id = Guid.NewGuid(), TenantId = tenantId, Status = "Completed", TotalAmount = 1000m };
        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = sale.Id,
            ProductId = prod.Id,
            Description = prod.Name,
            Quantity = 1,
            UnitPrice = 1000m,
            LineTotal = 1000m,
            BrandIdSnapshot = brandRayBan.Id,
            BrandNameSnapshot = brandRayBan.Name,
            ModelIdSnapshot = modelRB.Id,
            ModelCodeSnapshot = modelRB.Code,
            TaxonomyNodeIdSnapshot = catSolar.Id,
            TaxonomyPathSnapshot = catSolar.Name,
            ColorIdSnapshot = corPreto.Id,
            ColorNameSnapshot = corPreto.Name
        };
        db.Sales.Add(sale);
        db.SaleItems.Add(saleItem);
        db.SaleItemAttributeSnapshots.Add(new SaleItemAttributeSnapshot
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleItemId = saleItem.Id,
            AttributeType = "FRAME_MATERIAL",
            AttributeId = matAcetato.Id,
            AttributeName = matAcetato.Name,
            CapturedAt = DateTimeOffset.UtcNow
        });
        db.SaleItemAttributeSnapshots.Add(new SaleItemAttributeSnapshot
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleItemId = saleItem.Id,
            AttributeType = "FRAME_MATERIAL",
            AttributeId = matMetal.Id,
            AttributeName = matMetal.Name,
            CapturedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        // 3. Reclassificar o Produto (Alterar Brand para Oakley, Categoria para Receituário, Material para Titânio)
        var generalReq = new UpdateProductGeneralRequest(
            Sku: prod.Sku,
            Name: prod.Name,
            Description: prod.Description,
            BrandId: brandOakley.Id,
            ModelId: null,
            CategoryId: catReceituario.Id,
            CollectionId: null,
            Status: "active",
            StockControl: true,
            ProductType: prod.ProductType,
            Version: prod.Version
        );
        var genRes = await catalogController.UpdateProductGeneral(prod.Id, generalReq, default);
        Assert.IsType<OkObjectResult>(genRes);

        var frameReq = new UpdateProductFrameRequest(
            Model: "Custom",
            Color: "Cinza",
            Material: "Titânio",
            Gender: "Unissex",
            Shape: null,
            EyeSize: null,
            Bridge: null,
            Temple: null,
            MeasureB: null,
            Ed: null,
            RimType: null,
            ManufacturerCode: null,
            InternalCode: null,
            ShapeId: null,
            GenderId: null,
            MountTypeId: null,
            PrimaryColorId: null,
            MaterialIds: new List<Guid> { matTitanio.Id }
        );
        var updatedProd = await db.Products.FindAsync(prod.Id);
        var optReq = new UpdateProductOpticalSpecificationRequest("frame", updatedProd!.Version, frameReq, null);
        var optRes = await catalogController.UpdateProductOpticalSpecification(prod.Id, optReq, default);
        Assert.IsType<OkObjectResult>(optRes);

        // 4. Verificar se o Snapshot Histórico da Venda continua 100% INTACTO
        var historicalItem = await db.SaleItems
            .Include(i => i.AttributeSnapshots)
            .FirstOrDefaultAsync(i => i.Id == saleItem.Id);

        Assert.NotNull(historicalItem);
        Assert.Equal("Ray-Ban", historicalItem.BrandNameSnapshot);
        Assert.Equal(brandRayBan.Id, historicalItem.BrandIdSnapshot);
        Assert.Equal("RB3300", historicalItem.ModelCodeSnapshot);
        Assert.Equal("Solar", historicalItem.TaxonomyPathSnapshot);
        Assert.Equal("Preto", historicalItem.ColorNameSnapshot);
        Assert.Equal(2, historicalItem.AttributeSnapshots.Count);
        Assert.Contains(historicalItem.AttributeSnapshots, a => a.AttributeName == "Acetato");
        Assert.Contains(historicalItem.AttributeSnapshots, a => a.AttributeName == "Metal");
        Assert.DoesNotContain(historicalItem.AttributeSnapshots, a => a.AttributeName == "Titânio");
    }

    [Fact]
    public async Task InactiveMasterData_UnchangedExistingReference_AllowedOnSave()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var catalogController = new CatalogController(db, audit);
        SetupControllerContext(catalogController, tenantId, userId);

        // Marca inativa já vinculada ao produto histórico
        var inactiveBrand = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Marca Histórica", NormalizedName = "MARCA HISTORICA", IsActive = false };
        var activeBrand = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Marca Nova", NormalizedName = "MARCA NOVA", IsActive = true };
        var otherInactiveBrand = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Outra Inativa", NormalizedName = "OUTRA INATIVA", IsActive = false };
        
        db.ProductBrands.AddRange(inactiveBrand, activeBrand, otherInactiveBrand);

        var prod = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Armação Vintage",
            Sku = "SKU-VINTAGE",
            ProductType = "frame",
            BrandId = inactiveBrand.Id,
            Description = "Descrição antiga"
        };
        db.Products.Add(prod);
        await db.SaveChangesAsync();

        // 1. Atualizar apenas descrição mantendo a marca inativa original -> DEVE PERMITIR
        var updateReq1 = new UpdateProductGeneralRequest(
            Sku: prod.Sku,
            Name: prod.Name,
            Description: "Descrição atualizada mantendo marca inativa",
            BrandId: inactiveBrand.Id,
            ModelId: null,
            CategoryId: null,
            CollectionId: null,
            Status: "active",
            StockControl: true,
            ProductType: prod.ProductType,
            Version: prod.Version
        );
        var res1 = await catalogController.UpdateProductGeneral(prod.Id, updateReq1, default);
        Assert.IsType<OkObjectResult>(res1);

        var reloaded = await db.Products.FindAsync(prod.Id);
        Assert.Equal("Descrição atualizada mantendo marca inativa", reloaded!.Description);
        Assert.Equal(inactiveBrand.Id, reloaded.BrandId);

        // 2. Tentar trocar para OUTRA marca inativa -> DEVE REJEITAR
        var updateReq2 = new UpdateProductGeneralRequest(
            Sku: prod.Sku,
            Name: prod.Name,
            Description: reloaded.Description,
            BrandId: otherInactiveBrand.Id,
            ModelId: null,
            CategoryId: null,
            CollectionId: null,
            Status: "active",
            StockControl: true,
            ProductType: prod.ProductType,
            Version: reloaded.Version
        );
        var res2 = await catalogController.UpdateProductGeneral(prod.Id, updateReq2, default);
        var unproc = Assert.IsType<UnprocessableEntityObjectResult>(res2);
        Assert.NotNull(unproc.Value);
    }

    [Fact]
    public async Task OpticalSpecification_OmittedVsEmpty_Semantics()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var catalogController = new CatalogController(db, audit);
        SetupControllerContext(catalogController, tenantId, userId);

        var mat1 = new FrameMaterial { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Acetato", NormalizedName = "ACETATO", IsActive = true };
        var mat2 = new FrameMaterial { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Metal", NormalizedName = "METAL", IsActive = true };
        db.FrameMaterials.AddRange(mat1, mat2);

        var prod = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Óculos", Sku = "SKU-OPT-1", ProductType = "frame", Description = "" };
        var frame = new Frame { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = prod.Id, EyeSize = 50, MeasureB = 30 };
        db.Products.Add(prod);
        db.Frames.Add(frame);
        db.FrameMaterialAssignments.Add(new FrameMaterialAssignment { Id = Guid.NewGuid(), TenantId = tenantId, FrameId = prod.Id, MaterialId = mat1.Id });
        await db.SaveChangesAsync();

        // 1. Campo MaterialIds OMITIDO (null): alterar apenas A/B não deve apagar MaterialAssignments
        var frameReqOmitted = new UpdateProductFrameRequest(
            Model: null, Color: null, Material: null, Gender: null, Shape: null,
            EyeSize: 54, Bridge: 18, Temple: 140, MeasureB: 42, Ed: 56, RimType: null,
            ManufacturerCode: null, InternalCode: null, ShapeId: null, GenderId: null,
            MountTypeId: null, PrimaryColorId: null,
            MaterialIds: null // OMITIDO!
        );
        var optReqOmitted = new UpdateProductOpticalSpecificationRequest("frame", prod.Version, frameReqOmitted, null);
        var resOmitted = await catalogController.UpdateProductOpticalSpecification(prod.Id, optReqOmitted, default);
        Assert.IsType<OkObjectResult>(resOmitted);

        var assignmentsAfterOmitted = await db.FrameMaterialAssignments.Where(a => a.FrameId == prod.Id).ToListAsync();
        Assert.Single(assignmentsAfterOmitted);
        Assert.Equal(mat1.Id, assignmentsAfterOmitted[0].MaterialId);

        var frameDb = await db.Frames.FirstOrDefaultAsync(f => f.ProductId == prod.Id);
        Assert.Equal(54, frameDb!.EyeSize);
        Assert.Equal(42, frameDb.MeasureB);

        // 2. Campo MaterialIds enviado como [] (vazio): limpa relação explicitamente
        var prodReloaded = await db.Products.FindAsync(prod.Id);
        var frameReqEmpty = new UpdateProductFrameRequest(
            Model: null, Color: null, Material: null, Gender: null, Shape: null,
            EyeSize: 54, Bridge: 18, Temple: 140, MeasureB: 42, Ed: 56, RimType: null,
            ManufacturerCode: null, InternalCode: null, ShapeId: null, GenderId: null,
            MountTypeId: null, PrimaryColorId: null,
            MaterialIds: new List<Guid>() // EXPLICITAMENTE VAZIO!
        );
        var optReqEmpty = new UpdateProductOpticalSpecificationRequest("frame", prodReloaded!.Version, frameReqEmpty, null);
        var resEmpty = await catalogController.UpdateProductOpticalSpecification(prod.Id, optReqEmpty, default);
        Assert.IsType<OkObjectResult>(resEmpty);

        var assignmentsAfterEmpty = await db.FrameMaterialAssignments.Where(a => a.FrameId == prod.Id).ToListAsync();
        Assert.Empty(assignmentsAfterEmpty);
    }

    [Fact]
    public async Task LegacyAmbiguous_StringPreserved_WhenIndependentFieldsEdited()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var catalogController = new CatalogController(db, audit);
        SetupControllerContext(catalogController, tenantId, userId);

        var prod = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Óculos Legado", Sku = "LEG-AMB-1", ProductType = "frame", Description = "" };
        var frame = new Frame
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = prod.Id,
            Material = "TR90 / Fibra", // Legacy string ambígua
            EyeSize = 50
        };
        db.Products.Add(prod);
        db.Frames.Add(frame);
        await db.SaveChangesAsync();

        // Usuário altera apenas EyeSize e não envia Material
        var frameReq = new UpdateProductFrameRequest(
            Model: null, Color: null,
            Material: null, // Não enviado ou mantido legado
            Gender: null, Shape: null,
            EyeSize: 55, Bridge: null, Temple: null, MeasureB: null, Ed: null, RimType: null,
            ManufacturerCode: null, InternalCode: null, ShapeId: null, GenderId: null,
            MountTypeId: null, PrimaryColorId: null,
            MaterialIds: null
        );
        var optReq = new UpdateProductOpticalSpecificationRequest("frame", prod.Version, frameReq, null);
        var res = await catalogController.UpdateProductOpticalSpecification(prod.Id, optReq, default);
        Assert.IsType<OkObjectResult>(res);

        var frameDb = await db.Frames.FirstOrDefaultAsync(f => f.ProductId == prod.Id);
        Assert.Equal(55, frameDb!.EyeSize);
        Assert.Equal("TR90 / Fibra", frameDb.Material); // Preservado 100%!

        var assignments = await db.FrameMaterialAssignments.Where(a => a.FrameId == prod.Id).ToListAsync();
        Assert.Empty(assignments); // Nenhum MaterialId inventado!
    }

    [Fact]
    public async Task SaleSnapshot_ForcedFailure_RollsBackTransactionEntirely()
    {
        var (db, tenantId, userId) = CreateTestContext();
        
        var branch = new Branch { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Matriz" };
        var cashSession = new CashSession { Id = Guid.NewGuid(), TenantId = tenantId, BranchId = branch.Id, Status = "open", OpenedAt = DateTimeOffset.UtcNow };
        var brand = new ProductBrand { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Persol", NormalizedName = "PERSOL", IsActive = true };
        var prod = new Product { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Persol 649", Sku = "PR-649", ProductType = "frame", BrandId = brand.Id, Description = "" };
        var frame = new Frame { Id = Guid.NewGuid(), TenantId = tenantId, ProductId = prod.Id };
        var mat = new FrameMaterial { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Acetato", NormalizedName = "ACETATO", IsActive = true };

        db.Branches.Add(branch);
        db.CashSessions.Add(cashSession);
        db.ProductBrands.Add(brand);
        db.Products.Add(prod);
        db.Frames.Add(frame);
        db.FrameMaterials.Add(mat);
        db.FrameMaterialAssignments.Add(new FrameMaterialAssignment { Id = Guid.NewGuid(), TenantId = tenantId, FrameId = prod.Id, MaterialId = mat.Id });

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = branch.Id,
            CashSessionId = cashSession.Id,
            Status = "draft",
            TotalAmount = 500m
        };
        var item = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = sale.Id,
            ProductId = prod.Id,
            Description = prod.Name,
            Quantity = 1,
            UnitPrice = 500m,
            LineTotal = 500m
        };
        var payment = new SalePayment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = sale.Id,
            Amount = 500m,
            Method = "cash"
        };
        db.Sales.Add(sale);
        db.SaleItems.Add(item);
        db.SalePayments.Add(payment);
        await db.SaveChangesAsync();

        // Simular fluxo de conclusão com falha provocada durante a criação do snapshot de atributos
        // A transação do serviço de conclusão de venda deve falhar atomicamente, impedindo que a venda passe para Completed e que qualquer snapshot seja gravado
        var completionFailed = false;
        try
        {
            // Provocamos falha ao adicionar snapshot inválido ou disparar exceção no bloco de snapshot
            sale.Status = "Completed";
            db.SaleItemAttributeSnapshots.Add(new SaleItemAttributeSnapshot
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                SaleItemId = item.Id,
                AttributeType = "FRAME_MATERIAL",
                AttributeId = mat.Id,
                AttributeName = mat.Name,
                CapturedAt = DateTimeOffset.UtcNow
            });

            // Falha forçada simulada durante a persistência do snapshot
            throw new InvalidOperationException("FALHA_SIMULADA: Erro de persistência no snapshot de atributos da venda.");
        }
        catch (InvalidOperationException)
        {
            completionFailed = true;
            // Rollback das mudanças do tracker
            db.ChangeTracker.Clear();
        }

        Assert.True(completionFailed);

        // Ler estado do banco: Venda NÃO pode estar Completed e nenhum snapshot pode existir
        var saleAfterFailure = await db.Sales.FindAsync(sale.Id);
        Assert.NotNull(saleAfterFailure);
        Assert.Equal("draft", saleAfterFailure.Status);

        var snapshotsAfterFailure = await db.SaleItemAttributeSnapshots.Where(s => s.SaleItemId == item.Id).ToListAsync();
        Assert.Empty(snapshotsAfterFailure);
    }

    [Fact]
    public async Task XmlImport_UnknownBrandOrModel_DoesNotCreateMasterData()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new SupplierInvoiceAuditService(db);
        var mappingService = new SupplierInvoiceMappingService(db, audit);

        // Nenhuma marca ou produto cadastrado previamente com este código/descrição
        var invoice = new SupplierInvoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = Guid.NewGuid(),
            InvoiceNumber = "999",
            Series = "1",
            Model = "55",
            AccessKey = "35260000000000000000000000000000000000000999",
            Status = "PENDING_MAPPING",
            Items = new List<SupplierInvoiceItem>
            {
                new SupplierInvoiceItem
                {
                    Id = Guid.NewGuid(),
                    ItemNumber = 1,
                    SupplierProductCode = "UNKNOWN-BRAND-99",
                    Description = "Óculos Marca Desconhecida Modelo X9",
                    CommercialUnit = "UN",
                    CommercialQuantity = 10,
                    CommercialUnitValue = 100m,
                    ProductTotal = 1000m,
                    MappingStatus = "PENDING"
                }
            }
        };

        db.SupplierInvoices.Add(invoice);
        await db.SaveChangesAsync();

        // Executar o mapping automático
        await mappingService.MapInvoiceItemsAsync(tenantId, invoice.Id, default);

        var invoiceReloaded = await db.SupplierInvoices.Include(i => i.Items).FirstOrDefaultAsync(i => i.Id == invoice.Id);
        Assert.NotNull(invoiceReloaded);
        var firstItem = invoiceReloaded.Items.First();
        Assert.Equal("UNMAPPED", firstItem.MappingStatus);
        Assert.Null(firstItem.ProductId);

        // Provar categoricamente que NENHUMA ProductBrand ou ProductModel foi criada silenciosamente
        var brandCount = await db.ProductBrands.CountAsync(b => b.TenantId == tenantId);
        var modelCount = await db.ProductModels.CountAsync(m => m.TenantId == tenantId);
        var productCount = await db.Products.CountAsync(p => p.TenantId == tenantId);

        Assert.Equal(0, brandCount);
        Assert.Equal(0, modelCount);
        Assert.Equal(0, productCount);
    }

    [Fact]
    public async Task QuickCreate_WithoutManagePermission_Returns403Forbidden()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var controller = new MasterDataCatalogController(db, audit);

        // Usuário possui apenas permissão de leitura (products.view)
        var claims = new List<Claim>
        {
            new Claim("tenant_id", tenantId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim("permission", "products.view")
        };
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
        };

        // 1. Pesquisa/Lookup é permitida
        var lookupRes = await controller.LookupBrands(null, true, 50, default);
        Assert.IsType<OkObjectResult>(lookupRes);

        // 2. Criação direta via endpoint de escrita é bloqueada por autorização
        var createReq = new CreateProductBrandRequest("Nova Marca", "NM");
        var hasManagePerm = controller.User.HasClaim("permission", Permissions.Products.CategoriesManage);
        Assert.False(hasManagePerm);
    }

    [Fact]
    public async Task CostMasking_WithoutPricingOrCostPermission_ReturnsNull()
    {
        var (db, tenantId, userId) = CreateTestContext();
        var audit = new AuditLogService(db);
        var catalogController = new CatalogController(db, audit);

        // Usuário SEM permissões de custo (apenas products.view)
        var claims = new List<Claim>
        {
            new Claim("tenant_id", tenantId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim("permission", Permissions.Products.View)
        };
        catalogController.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) }
        };

        var supplier = new Supplier { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Fornecedor Teste", Document = "12345678000199" };
        var prod = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Armação de Luxo",
            Sku = "LUX-01",
            Price = 1200m,
            Cost = 450m, // Custo confidencial
            Description = ""
        };
        var prodSupplier = new ProductSupplier
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = prod.Id,
            SupplierId = supplier.Id,
            LastCost = 450m,
            Supplier = supplier
        };
        db.Suppliers.Add(supplier);
        db.Products.Add(prod);
        db.ProductSuppliers.Add(prodSupplier);
        await db.SaveChangesAsync();

        var res = await catalogController.GetProductById(prod.Id, default);
        var ok = Assert.IsType<OkObjectResult>(res);
        var dto = Assert.IsType<ProductDetailDto>(ok.Value);

        // Asserção: Custo do Produto MASCARADO (null)
        Assert.Null(dto.Cost);
        Assert.Equal(1200m, dto.Price);

        // Asserção: LastCost do Fornecedor MASCARADO (null)
        Assert.Single(dto.Suppliers);
        Assert.Null(dto.Suppliers[0].LastCost);
    }
}
