using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OticaSaas.Application.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Application.Validation;

public static class MasterDataValidator
{
    public static async Task<Result> ValidateProductGeneralAsync(
        AppDbContext db,
        Guid tenantId,
        Guid? brandId,
        Guid? modelId,
        Guid? categoryId,
        Guid? collectionId,
        Product? currentProduct = null,
        CancellationToken cancellationToken = default)
    {
        // 1. Validar BrandId
        if (brandId.HasValue && brandId.Value != Guid.Empty)
        {
            var brand = await db.ProductBrands
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == brandId.Value && b.TenantId == tenantId && b.DeletedAt == null, cancellationToken);

            if (brand == null)
                return Result.Failure("Marca informada não existe ou não pertence ao tenant atual.");

            // Se é um NOVO vínculo ou TROCA para marca inativa, rejeita. Se já estava associado no produto e não mudou, permite.
            var isUnchanged = currentProduct != null && currentProduct.BrandId == brandId.Value;
            if (!brand.IsActive && !isUnchanged)
                return Result.Failure("Marca selecionada está inativa.");
        }

        // 2. Validar ModelId e relacionamento com BrandId
        if (modelId.HasValue && modelId.Value != Guid.Empty)
        {
            if (!brandId.HasValue || brandId.Value == Guid.Empty)
                return Result.Failure("Não é possível associar um Modelo sem informar a Marca correspondente.");

            var model = await db.ProductModels
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == modelId.Value && m.TenantId == tenantId && m.DeletedAt == null, cancellationToken);

            if (model == null)
                return Result.Failure("Modelo informado não existe ou não pertence ao tenant atual.");

            if (model.BrandId != brandId.Value)
                return Result.Failure("MODEL_DOES_NOT_BELONG_TO_BRAND: O modelo selecionado não pertence à marca especificada.");

            var isUnchanged = currentProduct != null && currentProduct.ModelId == modelId.Value;
            if (!model.IsActive && !isUnchanged)
                return Result.Failure("Modelo selecionado está inativo.");
        }

        // 3. Validar CategoryId e NodeType
        if (categoryId.HasValue && categoryId.Value != Guid.Empty)
        {
            var cat = await db.ProductCategories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == categoryId.Value && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

            if (cat == null)
                return Result.Failure("Categoria informada não existe ou não pertence ao tenant atual.");

            if (cat.NodeType == "GROUP")
                return Result.Failure("INVALID_TAXONOMY_PARENT: Um nó raiz do tipo GROUP não pode ser usado como categoria final de produto. Selecione uma CATEGORY ou SUBGROUP.");

            var isUnchanged = currentProduct != null && currentProduct.CategoryId == categoryId.Value;
            if (!cat.IsActive && !isUnchanged)
                return Result.Failure("Categoria selecionada está inativa.");
        }

        // 4. Validar CollectionId
        if (collectionId.HasValue && collectionId.Value != Guid.Empty)
        {
            var col = await db.ProductCollections
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == collectionId.Value && c.TenantId == tenantId && c.DeletedAt == null, cancellationToken);

            if (col == null)
                return Result.Failure("Coleção informada não existe ou não pertence ao tenant atual.");
        }

        return Result.Success();
    }

    public static async Task<Result> ValidateOpticalFrameAsync(
        AppDbContext db,
        Guid tenantId,
        Guid? shapeId,
        Guid? genderId,
        Guid? mountTypeId,
        Guid? primaryColorId,
        IReadOnlyList<Guid>? materialIds,
        Frame? currentFrame = null,
        IReadOnlyList<Guid>? currentMaterialIds = null,
        CancellationToken cancellationToken = default)
    {
        if (shapeId.HasValue && shapeId.Value != Guid.Empty)
        {
            var entity = await db.FrameShapes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == shapeId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
            if (entity == null) return Result.Failure("Formato da armação informado não pertence a este tenant.");
            var isUnchanged = currentFrame != null && currentFrame.ShapeId == shapeId.Value;
            if (!entity.IsActive && !isUnchanged) return Result.Failure("Formato da armação selecionado está inativo.");
        }

        if (genderId.HasValue && genderId.Value != Guid.Empty)
        {
            var entity = await db.CatalogGenders.AsNoTracking().FirstOrDefaultAsync(x => x.Id == genderId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
            if (entity == null) return Result.Failure("Gênero informado não pertence a este tenant.");
            var isUnchanged = currentFrame != null && currentFrame.GenderId == genderId.Value;
            if (!entity.IsActive && !isUnchanged) return Result.Failure("Gênero selecionado está inativo.");
        }

        if (mountTypeId.HasValue && mountTypeId.Value != Guid.Empty)
        {
            var entity = await db.FrameMountTypes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == mountTypeId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
            if (entity == null) return Result.Failure("Tipo de montagem informado não pertence a este tenant.");
            var isUnchanged = currentFrame != null && currentFrame.MountTypeId == mountTypeId.Value;
            if (!entity.IsActive && !isUnchanged) return Result.Failure("Tipo de montagem selecionado está inativo.");
        }

        if (primaryColorId.HasValue && primaryColorId.Value != Guid.Empty)
        {
            var entity = await db.CatalogColors.AsNoTracking().FirstOrDefaultAsync(x => x.Id == primaryColorId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
            if (entity == null) return Result.Failure("Cor primária informada não pertence a este tenant.");
            var isUnchanged = currentFrame != null && currentFrame.PrimaryColorId == primaryColorId.Value;
            if (!entity.IsActive && !isUnchanged) return Result.Failure("Cor primária selecionada está inativa.");
        }

        if (materialIds != null && materialIds.Count > 0)
        {
            var distinctIds = materialIds.Distinct().ToList();
            var materials = await db.FrameMaterials
                .AsNoTracking()
                .Where(x => x.TenantId == tenantId && distinctIds.Contains(x.Id) && x.DeletedAt == null)
                .ToListAsync(cancellationToken);

            if (materials.Count != distinctIds.Count)
                return Result.Failure("Um ou mais materiais de armação informados não existem ou não pertencem ao tenant atual.");

            var currentSet = currentMaterialIds != null ? new HashSet<Guid>(currentMaterialIds) : new HashSet<Guid>();
            foreach (var mat in materials)
            {
                var isUnchanged = currentSet.Contains(mat.Id);
                if (!mat.IsActive && !isUnchanged)
                    return Result.Failure($"Material '{mat.Name}' selecionado está inativo.");
            }
        }

        return Result.Success();
    }

    public static async Task<Result> ValidateOpticalLensAsync(
        AppDbContext db,
        Guid tenantId,
        Guid? manufacturerId,
        Guid? lineId,
        Guid? designId,
        Guid? materialId,
        Guid? refractiveIndexId,
        IReadOnlyList<Guid>? treatmentIds,
        Lens? currentLens = null,
        IReadOnlyList<Guid>? currentTreatmentIds = null,
        CancellationToken cancellationToken = default)
    {
        if (manufacturerId.HasValue && manufacturerId.Value != Guid.Empty)
        {
            var entity = await db.LensManufacturers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == manufacturerId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
            if (entity == null) return Result.Failure("Fabricante de lentes informado não pertence a este tenant.");
            var isUnchanged = currentLens != null && currentLens.ManufacturerId == manufacturerId.Value;
            if (!entity.IsActive && !isUnchanged) return Result.Failure("Fabricante de lentes selecionado está inativo.");
        }

        if (lineId.HasValue && lineId.Value != Guid.Empty)
        {
            if (!manufacturerId.HasValue || manufacturerId.Value == Guid.Empty)
                return Result.Failure("Não é possível associar uma Linha de Lente sem informar o Fabricante correspondente.");

            var line = await db.LensLines
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == lineId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);

            if (line == null)
                return Result.Failure("Linha de lentes informada não pertence a este tenant.");

            if (line.ManufacturerId != manufacturerId.Value)
                return Result.Failure("LENS_LINE_DOES_NOT_BELONG_TO_MANUFACTURER: A linha de lente selecionada não pertence ao fabricante especificado.");

            var isUnchanged = currentLens != null && currentLens.LineId == lineId.Value;
            if (!line.IsActive && !isUnchanged) return Result.Failure("Linha de lentes selecionada está inativa.");
        }

        if (designId.HasValue && designId.Value != Guid.Empty)
        {
            var entity = await db.LensDesigns.AsNoTracking().FirstOrDefaultAsync(x => x.Id == designId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
            if (entity == null) return Result.Failure("Design de lente informado não pertence a este tenant.");
            var isUnchanged = currentLens != null && currentLens.DesignId == designId.Value;
            if (!entity.IsActive && !isUnchanged) return Result.Failure("Design de lente selecionado está inativo.");
        }

        if (materialId.HasValue && materialId.Value != Guid.Empty)
        {
            var entity = await db.LensMaterials.AsNoTracking().FirstOrDefaultAsync(x => x.Id == materialId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
            if (entity == null) return Result.Failure("Material de lente informado não pertence a este tenant.");
            var isUnchanged = currentLens != null && currentLens.MaterialId == materialId.Value;
            if (!entity.IsActive && !isUnchanged) return Result.Failure("Material de lente selecionado está inativo.");
        }

        if (refractiveIndexId.HasValue && refractiveIndexId.Value != Guid.Empty)
        {
            var entity = await db.LensRefractiveIndexes.AsNoTracking().FirstOrDefaultAsync(x => x.Id == refractiveIndexId.Value && x.TenantId == tenantId && x.DeletedAt == null, cancellationToken);
            if (entity == null) return Result.Failure("Índice de refração informado não pertence a este tenant.");
            var isUnchanged = currentLens != null && currentLens.RefractiveIndexId == refractiveIndexId.Value;
            if (!entity.IsActive && !isUnchanged) return Result.Failure("Índice de refração selecionado está inativo.");
        }

        if (treatmentIds != null && treatmentIds.Count > 0)
        {
            var distinctIds = treatmentIds.Distinct().ToList();
            var treatments = await db.LensTreatments
                .AsNoTracking()
                .Where(x => x.TenantId == tenantId && distinctIds.Contains(x.Id) && x.DeletedAt == null)
                .ToListAsync(cancellationToken);

            if (treatments.Count != distinctIds.Count)
                return Result.Failure("Um ou mais tratamentos de lentes informados não existem ou não pertencem ao tenant atual.");

            var currentSet = currentTreatmentIds != null ? new HashSet<Guid>(currentTreatmentIds) : new HashSet<Guid>();
            foreach (var t in treatments)
            {
                var isUnchanged = currentSet.Contains(t.Id);
                if (!t.IsActive && !isUnchanged)
                    return Result.Failure($"Tratamento '{t.Name}' selecionado está inativo.");
            }
        }

        return Result.Success();
    }
}
