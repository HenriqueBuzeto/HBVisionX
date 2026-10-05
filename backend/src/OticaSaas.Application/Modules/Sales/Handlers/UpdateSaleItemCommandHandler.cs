using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.Commands;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Sales.Handlers;

public class UpdateSaleItemCommandHandler : ICommandHandler<UpdateSaleItemCommand, Result>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly SalesRepository _repository;
    private readonly AppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UpdateSaleItemCommandHandler> _logger;

    public UpdateSaleItemCommandHandler(
        ICurrentTenant currentTenant,
        SalesRepository repository,
        AppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ILogger<UpdateSaleItemCommandHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(UpdateSaleItemCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
            return Result.Failure("Tenant não autenticado");

        var sale = await _repository.GetByIdForUpdateAsync(command.SaleId, _currentTenant.TenantId!.Value, cancellationToken);

        if (sale == null)
        {
            _logger.LogWarning("Venda não encontrada - TenantId: {TenantId} - SaleId: {SaleId}", _currentTenant.TenantId, command.SaleId);
            return Result.Failure("Venda não encontrada.");
        }

        if (sale.Status != "draft" && sale.Status != "pending_payment")
        {
            _logger.LogWarning("Venda não está em draft ou pending_payment - TenantId: {TenantId} - SaleId: {SaleId} - Status: {Status}", _currentTenant.TenantId, sale.Id, sale.Status);
            return Result.Failure("Apenas vendas em draft ou pending_payment podem ter itens alterados.");
        }

        var item = await _repository.GetItemByIdAsync(command.ItemId, _currentTenant.TenantId.Value, cancellationToken);

        if (item == null || item.SaleId != sale.Id)
        {
            _logger.LogWarning("Item não encontrado - TenantId: {TenantId} - SaleId: {SaleId} - ItemId: {ItemId}", _currentTenant.TenantId, sale.Id, command.ItemId);
            return Result.Failure("Item não encontrado.");
        }

        var request = command.Request;

        if (request.Quantity <= 0)
        {
            return Result.Failure("Quantidade deve ser maior que zero.");
        }

        if (request.UnitPrice < 0)
        {
            return Result.Failure("Preço unitário não pode ser negativo.");
        }

        // Validar estoque disponível (opcional, dependendo da configuração)
        if (item.ProductId.HasValue)
        {
            var stockBalance = await _dbContext.StockBalances
                .AsNoTracking()
                .FirstOrDefaultAsync(sb => sb.TenantId == _currentTenant.TenantId.Value && sb.BranchId == sale.BranchId && sb.ProductId == item.ProductId.Value, cancellationToken);

            if (stockBalance != null)
            {
                var currentQty = item.Quantity;
                var newQty = request.Quantity;
                var qtyDifference = newQty - currentQty;

                var available = stockBalance.PhysicalQuantity
                    - stockBalance.ReservedQuantity
                    - stockBalance.LegacyInTransferQuantity
                    - stockBalance.LegacyInConditionalQuantity
                    - stockBalance.BlockedQuantity;

                if (qtyDifference > 0 && available < qtyDifference)
                {
                    return Result.Failure("Estoque insuficiente para a quantidade solicitada.");
                }
            }
        }

        // Atualizar item
        var lineTotal = request.Quantity * request.UnitPrice;
        var discountValue = lineTotal * (item.DiscountPercentage / 100);

        item.Quantity = request.Quantity;
        item.UnitPrice = request.UnitPrice;
        item.Description = request.Description ?? item.Description;
        item.LineTotal = lineTotal - discountValue;
        item.DiscountValue = discountValue;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        _repository.UpdateItem(item);

        // Atualizar totais da venda recalculando todos os itens
        var allItems = await _repository.ListItemsForSaleAsync(sale.Id, cancellationToken);
        sale.SubtotalAmount = allItems.Sum(si => si.LineTotal + si.DiscountValue);
        sale.DiscountAmount = allItems.Sum(si => si.DiscountValue);
        sale.TotalAmount = allItems.Sum(si => si.LineTotal);
        sale.UpdatedAt = DateTimeOffset.UtcNow;

        _repository.Update(sale);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Item atualizado na venda - TenantId: {TenantId} - SaleId: {SaleId} - SaleItemId: {SaleItemId}",
            _currentTenant.TenantId, sale.Id, item.Id);

        return Result.Success();
    }
}
