using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.Commands;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Sales.Handlers;

public class AddSaleItemCommandHandler : ICommandHandler<AddSaleItemCommand, Result<Guid>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly SalesRepository _repository;
    private readonly AppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AddSaleItemCommandHandler> _logger;

    public AddSaleItemCommandHandler(
        ICurrentTenant currentTenant,
        SalesRepository repository,
        AppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ILogger<AddSaleItemCommandHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(AddSaleItemCommand command, CancellationToken cancellationToken)
    {
        var tenantId = command.TenantId;
        
        if (tenantId == null)
            return Result<Guid>.Failure("Tenant não informado");

        var sale = await _repository.GetByIdForUpdateAsync(command.SaleId, tenantId.Value, cancellationToken);

        if (sale == null)
        {
            _logger.LogWarning("Venda não encontrada - TenantId: {TenantId} - SaleId: {SaleId}", tenantId, command.SaleId);
            return Result<Guid>.Failure("Venda não encontrada.");
        }

        if (sale.Status != "draft")
        {
            _logger.LogWarning("Venda não está em draft - TenantId: {TenantId} - SaleId: {SaleId} - Status: {Status}", tenantId, sale.Id, sale.Status);
            return Result<Guid>.Failure("Apenas vendas em rascunho podem ter itens adicionados.");
        }

        var product = await _dbContext.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == command.Request.ProductId && p.TenantId == tenantId.Value && p.DeletedAt == null, cancellationToken);

        if (product == null)
        {
            _logger.LogWarning("Produto não encontrado - TenantId: {TenantId} - ProductId: {ProductId}", tenantId, command.Request.ProductId);
            return Result<Guid>.Failure("Produto não encontrado.");
        }

        var request = command.Request;
        var lineTotal = request.Quantity * request.UnitPrice;
        var discountValue = lineTotal * (request.DiscountPercentage / 100);

        var saleItem = new SaleItem
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId.Value,
            SaleId = sale.Id,
            BranchId = sale.BranchId,
            ProductId = request.ProductId,
            Description = request.Description ?? product.Name,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            LineTotal = lineTotal - discountValue,
            DiscountSource = request.DiscountSource,
            DiscountRuleId = request.DiscountRuleId,
            DiscountPercentage = request.DiscountPercentage,
            DiscountValue = discountValue,
            DiscountApprovedByUserId = request.DiscountApprovedByUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _repository.AddItem(saleItem);

        // Atualizar totais da venda incluindo o item atual
        var existingItems = await _repository.ListItemsForSaleAsync(sale.Id, cancellationToken);
        var allItems = existingItems.Where(si => si.Id != saleItem.Id).ToList();
        allItems.Add(saleItem);
        
        var totalLineTotal = allItems.Sum(si => si.LineTotal);
        var totalDiscountValue = allItems.Sum(si => si.DiscountValue);
        
        sale.SubtotalAmount = totalLineTotal + totalDiscountValue;
        sale.DiscountAmount = totalDiscountValue;
        sale.TotalAmount = totalLineTotal;
        sale.UpdatedAt = DateTimeOffset.UtcNow;

        _logger.LogInformation("Atualizando totais da venda - TenantId: {TenantId} - SaleId: {SaleId} - TotalAmount: {TotalAmount} - ItemCount: {ItemCount}", 
            tenantId, sale.Id, sale.TotalAmount, allItems.Count);

        _repository.Update(sale);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Item adicionado à venda - TenantId: {TenantId} - SaleId: {SaleId} - SaleItemId: {SaleItemId} - ProductId: {ProductId}",
            tenantId, sale.Id, saleItem.Id, saleItem.ProductId);

        return Result<Guid>.Success(saleItem.Id);
    }
}
