using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using Xunit;

namespace OticaSaas.Api.Tests;

public class MasterDataEnterpriseEvolutionTests
{
    private AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task Product_CanReference_BrandAndModel_WithSingleTaxonomyPointer()
    {
        using var db = CreateDbContext();
        var tenantId = Guid.NewGuid();

        var brand = new ProductBrand
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Ray-Ban",
            NormalizedName = "RAY-BAN",
            Code = "RB",
            IsActive = true
        };
        db.ProductBrands.Add(brand);

        var model = new ProductModel
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BrandId = brand.Id,
            Name = "RB3300",
            Code = "RB3300",
            NormalizedCode = "RB3300",
            IsActive = true
        };
        db.ProductModels.Add(model);

        var group = new ProductCategory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Óculos",
            NormalizedName = "OCULOS",
            NodeType = "GROUP",
            ParentId = null
        };
        db.ProductCategories.Add(group);

        var category = new ProductCategory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Armações",
            NormalizedName = "ARMACOES",
            NodeType = "CATEGORY",
            ParentId = group.Id
        };
        db.ProductCategories.Add(category);

        var subgroup = new ProductCategory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Solar",
            NormalizedName = "SOLAR",
            NodeType = "SUBGROUP",
            ParentId = category.Id
        };
        db.ProductCategories.Add(subgroup);

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Sku = "2461",
            Name = "Ray-Ban RB3300 Solar",
            BrandId = brand.Id,
            ModelId = model.Id,
            CategoryId = subgroup.Id, // Único ponteiro canônico para o nó folha
            Price = 1050m,
            Cost = 504.42m
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        // Validar leitura e integridade da hierarquia
        var savedProd = await db.Products
            .Include(p => p.Brand)
            .Include(p => p.Model)
            .Include(p => p.Category).ThenInclude(c => c.Parent).ThenInclude(p => p.Parent)
            .FirstOrDefaultAsync(p => p.Id == product.Id);

        Assert.NotNull(savedProd);
        Assert.Equal("Ray-Ban", savedProd.Brand?.Name);
        Assert.Equal("RB3300", savedProd.Model?.Code);
        Assert.Equal("Solar", savedProd.Category?.Name);
        Assert.Equal("Armações", savedProd.Category?.Parent?.Name);
        Assert.Equal("Óculos", savedProd.Category?.Parent?.Parent?.Name);
    }

    [Fact]
    public async Task Frame_SupportsMultipleMaterials_ViaAssignment_AndCanonicalAttributes()
    {
        using var db = CreateDbContext();
        var tenantId = Guid.NewGuid();

        var prod = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = "Armação Híbrida",
            ProductType = "frame"
        };
        db.Products.Add(prod);

        var mat1 = new FrameMaterial { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Acetato", NormalizedName = "ACETATO" };
        var mat2 = new FrameMaterial { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Metal", NormalizedName = "METAL" };
        db.FrameMaterials.AddRange(mat1, mat2);

        var shape = new FrameShape { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Retangular", NormalizedName = "RETANGULAR" };
        var gender = new CatalogGender { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Unissex", Code = "UNI" };
        var mount = new FrameMountType { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Aro Fechado", NormalizedName = "ARO FECHADO" };
        var color = new CatalogColor { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Preto", NormalizedName = "PRETO", HexCode = "#000000" };
        db.FrameShapes.Add(shape);
        db.CatalogGenders.Add(gender);
        db.FrameMountTypes.Add(mount);
        db.CatalogColors.Add(color);

        var frame = new Frame
        {
            ProductId = prod.Id,
            TenantId = tenantId,
            EyeSize = 55,
            Bridge = 17,
            Temple = 140,
            ShapeId = shape.Id,
            GenderId = gender.Id,
            MountTypeId = mount.Id,
            PrimaryColorId = color.Id
        };
        db.Frames.Add(frame);

        var assign1 = new FrameMaterialAssignment { Id = Guid.NewGuid(), TenantId = tenantId, FrameId = frame.ProductId, MaterialId = mat1.Id, IsMain = true };
        var assign2 = new FrameMaterialAssignment { Id = Guid.NewGuid(), TenantId = tenantId, FrameId = frame.ProductId, MaterialId = mat2.Id, IsMain = false };
        db.FrameMaterialAssignments.AddRange(assign1, assign2);

        await db.SaveChangesAsync();

        var savedFrame = await db.Frames
            .Include(f => f.ShapeEntity)
            .Include(f => f.GenderEntity)
            .Include(f => f.MountType)
            .Include(f => f.PrimaryColor)
            .Include(f => f.MaterialAssignments).ThenInclude(a => a.Material)
            .FirstOrDefaultAsync(f => f.ProductId == prod.Id);

        Assert.NotNull(savedFrame);
        Assert.Equal("Retangular", savedFrame.ShapeEntity?.Name);
        Assert.Equal("UNI", savedFrame.GenderEntity?.Code);
        Assert.Equal("Aro Fechado", savedFrame.MountType?.Name);
        Assert.Equal("Preto", savedFrame.PrimaryColor?.Name);
        Assert.Equal(2, savedFrame.MaterialAssignments.Count);
        Assert.Contains(savedFrame.MaterialAssignments, a => a.Material?.Name == "Acetato");
        Assert.Contains(savedFrame.MaterialAssignments, a => a.Material?.Name == "Metal");
    }

    [Fact]
    public async Task SaleItem_HistoricalSnapshot_PreservesFactsImmutably()
    {
        using var db = CreateDbContext();
        var tenantId = Guid.NewGuid();

        var sale = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Status = "Completed",
            TotalAmount = 1050m
        };
        db.Sales.Add(sale);

        var item = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = sale.Id,
            Description = "Ray-Ban RB3300",
            Quantity = 1,
            UnitPrice = 1050m,
            LineTotal = 1050m,
            BrandNameSnapshot = "Ray-Ban",
            ModelCodeSnapshot = "RB3300",
            TaxonomyPathSnapshot = "Óculos > Armações > Solar",
            ShapeNameSnapshot = "Retangular",
            GenderNameSnapshot = "Unissex",
            ColorNameSnapshot = "Preto"
        };
        db.SaleItems.Add(item);

        var snapMat1 = new SaleItemAttributeSnapshot
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleItemId = item.Id,
            AttributeType = "FRAME_MATERIAL",
            AttributeId = Guid.NewGuid(),
            AttributeName = "Acetato"
        };
        var snapMat2 = new SaleItemAttributeSnapshot
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleItemId = item.Id,
            AttributeType = "FRAME_MATERIAL",
            AttributeId = Guid.NewGuid(),
            AttributeName = "Metal"
        };
        db.SaleItemAttributeSnapshots.AddRange(snapMat1, snapMat2);
        await db.SaveChangesAsync();

        var savedItem = await db.SaleItems
            .Include(i => i.AttributeSnapshots)
            .FirstOrDefaultAsync(i => i.Id == item.Id);

        Assert.NotNull(savedItem);
        Assert.Equal("Ray-Ban", savedItem.BrandNameSnapshot);
        Assert.Equal("RB3300", savedItem.ModelCodeSnapshot);
        Assert.Equal("Óculos > Armações > Solar", savedItem.TaxonomyPathSnapshot);
        Assert.Equal(2, savedItem.AttributeSnapshots.Count);
        Assert.All(savedItem.AttributeSnapshots, a => Assert.Equal("FRAME_MATERIAL", a.AttributeType));
    }
}
