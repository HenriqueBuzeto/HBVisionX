using Microsoft.EntityFrameworkCore;
using OticaSaas.Api.Contracts.Sales;
using OticaSaas.Api.Enums;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;

namespace OticaSaas.Api.Services;

public sealed class SaleDraftService
{
    private readonly AppDbContext _dbContext;
    private readonly AuditLogService _auditLogService;

    public SaleDraftService(AppDbContext dbContext, AuditLogService auditLogService)
    {
        _dbContext = dbContext;
        _auditLogService = auditLogService;
    }

    public async Task<Sale> CreateDraftAsync(Guid tenantId, Guid userId, CreateSaleDraftRequest request, CancellationToken cancellationToken)
    {
        if (request.BranchId == Guid.Empty) throw new InvalidOperationException("BranchId é obrigatório.");
        if (request.CashSessionId == Guid.Empty) throw new InvalidOperationException("CashSessionId é obrigatório.");

        var cashSession = await _dbContext.CashSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == request.CashSessionId, cancellationToken);

        if (cashSession is null) throw new InvalidOperationException("Caixa não encontrado.");
        if (!string.Equals(cashSession.Status, "open", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Caixa não está aberto.");
        if (cashSession.BranchId != request.BranchId)
            throw new InvalidOperationException("Caixa aberto pertence a outra filial.");

        var normalizedType = (request.Type ?? "sale").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedType)) normalizedType = "sale";

        var saleNumberResult = await _dbContext.Database
            .SqlQueryRaw<string>("SELECT public.fn_generate_sale_number();")
            .ToListAsync(cancellationToken);
        var saleNumber = saleNumberResult.FirstOrDefault();

        var entity = new Sale
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = request.BranchId,
            CashSessionId = request.CashSessionId,
            CustomerId = request.CustomerId,
            SellerUserId = request.SellerUserId,
            SellerProfileId = request.SellerProfileId,
            SaleNumber = saleNumber,
            Type = normalizedType,
            Status = SaleStatus.Draft.ToString(),
            SubtotalAmount = 0m,
            DiscountAmount = 0m,
            TotalAmount = 0m,
            Notes = request.Notes,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedBy = userId,
        };

        _dbContext.Sales.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _dbContext.SaleStatusHistories.Add(new SaleStatusHistory
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            BranchId = entity.BranchId,
            SaleId = entity.Id,
            FromStatus = null,
            ToStatus = SaleStatus.Draft.ToString(),
            Reason = "created",
            ChangedAt = DateTimeOffset.UtcNow,
            ChangedBy = userId,
        });
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Audit log
        await _auditLogService.LogAsync(
            tenantId: tenantId,
            action: "sale.created",
            entityType: "Sale",
            entityId: entity.Id,
            actorUserId: userId,
            branchId: entity.BranchId,
            before: null,
            after: new { entity.Id, entity.SaleNumber, entity.Type, entity.Status, entity.CustomerId, entity.SellerUserId, entity.SellerProfileId },
            metadata: new Dictionary<string, object?>
            {
                ["cash_session_id"] = request.CashSessionId,
                ["source"] = "pdv"
            },
            cancellationToken: cancellationToken);

        return entity;
    }

    public async Task<Sale> AddItemAsync(Guid tenantId, Guid userId, Guid saleId, AddSaleItemRequest request, CancellationToken cancellationToken)
    {
        if (request.ProductId == Guid.Empty) throw new InvalidOperationException("ProductId é obrigatório.");
        if (request.Quantity <= 0) throw new InvalidOperationException("Quantidade inválida.");
        if (request.UnitPrice < 0) throw new InvalidOperationException("Preço inválido.");

        var sale = await _dbContext.Sales
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == saleId && x.DeletedAt == null, cancellationToken);

        if (sale is null) throw new InvalidOperationException("Venda não encontrada.");
        if (!string.Equals(sale.Status, "draft", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Apenas vendas em rascunho podem ser alteradas.");

        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == request.ProductId && x.DeletedAt == null, cancellationToken);

        if (product is null) throw new InvalidOperationException("Produto não encontrado.");

        var desc = string.IsNullOrWhiteSpace(request.Description) ? product.Name : request.Description.Trim();
        var lineTotal = Math.Round(request.UnitPrice * request.Quantity, 2, MidpointRounding.AwayFromZero);

        var item = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            SaleId = sale.Id,
            BranchId = sale.BranchId,
            ProductId = request.ProductId,
            Description = desc,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            LineTotal = lineTotal,
            DiscountSource = request.DiscountSource,
            DiscountRuleId = request.DiscountRuleId,
            DiscountPercentage = request.DiscountPercentage,
            DiscountValue = request.DiscountValue,
            DiscountApprovedByUserId = request.DiscountApprovedByUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId,
            UpdatedBy = userId,
        };

        _dbContext.SaleItems.Add(item);

        sale.SubtotalAmount = sale.Items.Sum(x => x.LineTotal) + item.LineTotal;
        sale.TotalAmount = Math.Max(0, sale.SubtotalAmount - sale.DiscountAmount);
        sale.UpdatedAt = DateTimeOffset.UtcNow;
        sale.UpdatedBy = userId;

        await _dbContext.SaveChangesAsync(cancellationToken);

        // Audit log
        await _auditLogService.LogAsync(
            tenantId: tenantId,
            action: "sale.item_added",
            entityType: "SaleItem",
            entityId: item.Id,
            actorUserId: userId,
            branchId: sale.BranchId,
            before: null,
            after: new { item.Id, item.SaleId, item.ProductId, item.Description, item.Quantity, item.UnitPrice, item.LineTotal, item.DiscountSource, item.DiscountRuleId, item.DiscountPercentage, item.DiscountValue },
            metadata: new Dictionary<string, object?>
            {
                ["sale_id"] = saleId,
                ["source"] = "pdv"
            },
            cancellationToken: cancellationToken);

        return sale;
    }
}
