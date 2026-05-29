using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Enums;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class CommissionService
{
    private readonly AppDbContext _dbContext;

    public CommissionService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public sealed class CreateCommissionRequest
    {
        public Guid? SellerProfileId { get; set; }
        public Guid SaleId { get; set; }
        public Guid? SaleItemId { get; set; }
        public string CommissionType { get; set; } = "sale"; // "sale", "item", "category", "brand", "goal"
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Creates commission for a sale automatically.
    /// Idempotent: if commission already exists for the same sale/item/type, returns existing commission.
    /// </summary>
    public async Task<Commission?> CreateForSaleAsync(
        Guid tenantId,
        Guid? sellerProfileId,
        Guid saleId,
        CancellationToken cancellationToken)
    {
        // Find sale first to get seller profile if not provided
        var sale = await _dbContext.Sales
            .AsNoTracking()
            .FirstOrDefaultAsync(x => 
                x.TenantId == tenantId && 
                x.Id == saleId, 
                cancellationToken);

        if (sale is null)
        {
            return null;
        }

        // Use sale.SellerProfileId if not provided
        var finalSellerProfileId = sellerProfileId ?? sale.SellerProfileId;
        if (finalSellerProfileId is null)
        {
            return null;
        }

        // Check for duplicate commission (idempotent)
        var existingCommission = await _dbContext.Commissions
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.TenantId == tenantId &&
                x.SellerProfileId == finalSellerProfileId &&
                x.SaleId == saleId &&
                x.SaleItemId == null &&
                x.CommissionType == "sale" &&
                x.DeletedAt == null,
            cancellationToken);

        if (existingCommission is not null)
        {
            return existingCommission;
        }

        // Find seller profile
        var sellerProfile = await _dbContext.SellerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => 
                x.TenantId == tenantId && 
                x.Id == finalSellerProfileId, 
                cancellationToken);

        if (sellerProfile is null)
        {
            return null;
        }

        // Calculate base amount (use net amount after discount)
        var baseAmount = sale.TotalAmount - sale.DiscountAmount;
        var commissionPercent = sellerProfile.CommissionPercent;

        // Calculate commission by goal if applicable
        if (sellerProfile.MonthlyGoalAmount > 0)
        {
            commissionPercent = (baseAmount / sellerProfile.MonthlyGoalAmount) * sellerProfile.CommissionPercent;
        }

        var commissionAmount = baseAmount * (commissionPercent / 100);

        // Create commission
        var commission = new Commission
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SellerProfileId = finalSellerProfileId.Value,
            SaleId = saleId,
            SaleItemId = null,
            ProductId = null,
            ProductCategoryId = null,
            ProductBrandId = null,
            BaseAmount = baseAmount,
            CommissionPercent = commissionPercent,
            CommissionAmount = commissionAmount,
            CommissionType = "sale",
            Status = CommissionStatus.Pending.ToString(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.Commissions.Add(commission);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return commission;
    }

    /// <summary>
    /// Refunds all commissions for a sale.
    /// </summary>
    public async Task<int> RefundForSaleAsync(
        Guid tenantId,
        Guid saleId,
        string? refundReason,
        CancellationToken cancellationToken)
    {
        var commissions = await _dbContext.Commissions
            .Where(x =>
                x.TenantId == tenantId &&
                x.SaleId == saleId &&
                x.Status != "refunded" &&
                x.Status != "paid" &&
                x.DeletedAt == null)
            .ToListAsync(cancellationToken);

        var refundedCount = 0;

        foreach (var commission in commissions)
        {
            commission.Status = "refunded";
            commission.RefundedAt = DateTimeOffset.UtcNow;
            commission.RefundReason = refundReason ?? "Venda cancelada";
            commission.UpdatedAt = DateTimeOffset.UtcNow;
            refundedCount++;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return refundedCount;
    }

    /// <summary>
    /// Creates a commission manually with full control.
    /// </summary>
    public async Task<Commission> CreateAsync(
        Guid tenantId,
        Guid userId,
        CreateCommissionRequest request,
        CancellationToken cancellationToken)
    {
        // Find sale first to get seller profile if not provided
        var sale = await _dbContext.Sales
            .AsNoTracking()
            .FirstOrDefaultAsync(x => 
                x.TenantId == tenantId && 
                x.Id == request.SaleId, 
                cancellationToken);

        if (sale is null)
        {
            throw new InvalidOperationException("Venda não encontrada.");
        }

        // Use sale.SellerProfileId if not provided
        var finalSellerProfileId = request.SellerProfileId ?? sale.SellerProfileId;
        if (finalSellerProfileId is null)
        {
            throw new InvalidOperationException("Vendedor não definido na venda e não foi informado.");
        }

        // Check for duplicate commission
        var existingCommission = await _dbContext.Commissions
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.TenantId == tenantId &&
                x.SellerProfileId == finalSellerProfileId &&
                x.SaleId == request.SaleId &&
                x.SaleItemId == request.SaleItemId &&
                x.CommissionType == request.CommissionType &&
                x.DeletedAt == null,
            cancellationToken);

        if (existingCommission is not null)
        {
            throw new InvalidOperationException("Comissão já existe para esta venda/item/tipo.");
        }

        // Find seller profile
        var sellerProfile = await _dbContext.SellerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => 
                x.TenantId == tenantId && 
                x.Id == finalSellerProfileId, 
                cancellationToken);

        if (sellerProfile is null)
        {
            throw new InvalidOperationException("Perfil de vendedor não encontrado.");
        }

        decimal baseAmount = 0;
        decimal commissionPercent = sellerProfile.CommissionPercent;
        Guid? productId = null;
        Guid? categoryId = null;
        Guid? brandId = null;

        // Calculate base amount based on commission type (use net amount after discount)
        switch (request.CommissionType.ToLowerInvariant())
        {
            case "sale":
                baseAmount = sale.TotalAmount - sale.DiscountAmount;
                break;
            case "item":
                if (request.SaleItemId is null)
                {
                    throw new InvalidOperationException("SaleItemId é obrigatório para comissão por item.");
                }
                var saleItem = await _dbContext.SaleItems
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == request.SaleItemId, cancellationToken);
                if (saleItem is null)
                {
                    throw new InvalidOperationException("Item de venda não encontrado.");
                }
                baseAmount = saleItem.LineTotal - saleItem.DiscountValue;
                productId = saleItem.ProductId;
                break;
            case "category":
                if (request.SaleItemId is null)
                {
                    throw new InvalidOperationException("SaleItemId é obrigatório para comissão por categoria.");
                }
                var itemForCategory = await _dbContext.SaleItems
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .FirstOrDefaultAsync(x => x.Id == request.SaleItemId, cancellationToken);
                if (itemForCategory is null)
                {
                    throw new InvalidOperationException("Item de venda não encontrado.");
                }
                baseAmount = itemForCategory.LineTotal - itemForCategory.DiscountValue;
                productId = itemForCategory.ProductId;
                categoryId = itemForCategory.Product?.CategoryId;
                break;
            case "brand":
                if (request.SaleItemId is null)
                {
                    throw new InvalidOperationException("SaleItemId é obrigatório para comissão por marca.");
                }
                var itemForBrand = await _dbContext.SaleItems
                    .AsNoTracking()
                    .Include(x => x.Product)
                    .FirstOrDefaultAsync(x => x.Id == request.SaleItemId, cancellationToken);
                if (itemForBrand is null)
                {
                    throw new InvalidOperationException("Item de venda não encontrado.");
                }
                baseAmount = itemForBrand.LineTotal - itemForBrand.DiscountValue;
                productId = itemForBrand.ProductId;
                brandId = itemForBrand.Product?.BrandId;
                break;
            case "goal":
                baseAmount = sale.TotalAmount - sale.DiscountAmount;
                if (sellerProfile.MonthlyGoalAmount > 0)
                {
                    commissionPercent = (baseAmount / sellerProfile.MonthlyGoalAmount) * sellerProfile.CommissionPercent;
                }
                break;
            default:
                throw new InvalidOperationException("Tipo de comissão inválido.");
        }

        var commissionAmount = baseAmount * (commissionPercent / 100);

        // Create commission
        var commission = new Commission
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SellerProfileId = finalSellerProfileId.Value,
            SaleId = request.SaleId,
            SaleItemId = request.SaleItemId,
            ProductId = productId,
            ProductCategoryId = categoryId,
            ProductBrandId = brandId,
            BaseAmount = baseAmount,
            CommissionPercent = commissionPercent,
            CommissionAmount = commissionAmount,
            CommissionType = request.CommissionType,
            Status = CommissionStatus.Pending.ToString(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.Commissions.Add(commission);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return commission;
    }

    /// <summary>
    /// Blocks a commission.
    /// </summary>
    public async Task<Commission> BlockAsync(
        Guid tenantId,
        Guid commissionId,
        string reason,
        CancellationToken cancellationToken)
    {
        var commission = await _dbContext.Commissions
            .FirstOrDefaultAsync(x => 
                x.TenantId == tenantId && 
                x.Id == commissionId && 
                x.DeletedAt == null, 
            cancellationToken);

        if (commission is null)
        {
            throw new InvalidOperationException("Comissão não encontrada.");
        }

        commission.Status = CommissionStatus.Blocked.ToString();
        commission.BlockedReason = reason;
        commission.BlockedAt = DateTimeOffset.UtcNow;
        commission.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return commission;
    }

    /// <summary>
    /// Marks a commission as paid.
    /// </summary>
    public async Task<Commission> PayAsync(
        Guid tenantId,
        Guid commissionId,
        CancellationToken cancellationToken)
    {
        var commission = await _dbContext.Commissions
            .FirstOrDefaultAsync(x => 
                x.TenantId == tenantId && 
                x.Id == commissionId && 
                x.DeletedAt == null, 
            cancellationToken);

        if (commission is null)
        {
            throw new InvalidOperationException("Comissão não encontrada.");
        }

        if (commission.Status != CommissionStatus.Pending.ToString())
        {
            throw new InvalidOperationException("Comissão não está em status pending.");
        }

        commission.Status = "paid";
        commission.PaidAt = DateTimeOffset.UtcNow;
        commission.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return commission;
    }

    /// <summary>
    /// Refunds a specific commission.
    /// </summary>
    public async Task<Commission> RefundAsync(
        Guid tenantId,
        Guid commissionId,
        string? refundReason,
        CancellationToken cancellationToken)
    {
        var commission = await _dbContext.Commissions
            .FirstOrDefaultAsync(x => 
                x.TenantId == tenantId && 
                x.Id == commissionId && 
                x.DeletedAt == null, 
            cancellationToken);

        if (commission is null)
        {
            throw new InvalidOperationException("Comissão não encontrada.");
        }

        if (commission.Status == "refunded")
        {
            throw new InvalidOperationException("Comissão já foi estornada.");
        }

        if (commission.Status == "paid")
        {
            throw new InvalidOperationException("Comissão já foi paga, não é possível estornar.");
        }

        commission.Status = "refunded";
        commission.RefundedAt = DateTimeOffset.UtcNow;
        commission.RefundReason = refundReason ?? string.Empty;
        commission.UpdatedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return commission;
    }
}
