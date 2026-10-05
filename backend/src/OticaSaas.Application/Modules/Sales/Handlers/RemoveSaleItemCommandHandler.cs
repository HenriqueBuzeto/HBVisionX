using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.Commands;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Sales.Handlers;

public class RemoveSaleItemCommandHandler : ICommandHandler<RemoveSaleItemCommand, Result>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly SalesRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RemoveSaleItemCommandHandler> _logger;

    public RemoveSaleItemCommandHandler(
        ICurrentTenant currentTenant,
        SalesRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<RemoveSaleItemCommandHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(RemoveSaleItemCommand command, CancellationToken cancellationToken)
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
            return Result.Failure("Apenas vendas em draft ou pending_payment podem ter itens removidos.");
        }

        var item = await _repository.GetItemByIdAsync(command.ItemId, _currentTenant.TenantId.Value, cancellationToken);

        if (item == null || item.SaleId != sale.Id)
        {
            _logger.LogWarning("Item não encontrado - TenantId: {TenantId} - SaleId: {SaleId} - ItemId: {ItemId}", _currentTenant.TenantId, sale.Id, command.ItemId);
            return Result.Failure("Item não encontrado.");
        }

        _repository.RemoveItem(item);

        // Atualizar totais da venda recalculando todos os itens
        var allItems = await _repository.ListItemsForSaleAsync(sale.Id, cancellationToken);
        sale.SubtotalAmount = allItems.Sum(si => si.LineTotal + si.DiscountValue);
        sale.DiscountAmount = allItems.Sum(si => si.DiscountValue);
        sale.TotalAmount = allItems.Sum(si => si.LineTotal);
        sale.UpdatedAt = DateTimeOffset.UtcNow;

        _repository.Update(sale);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Item removido da venda - TenantId: {TenantId} - SaleId: {SaleId} - SaleItemId: {SaleItemId}",
            _currentTenant.TenantId, sale.Id, item.Id);

        return Result.Success();
    }
}
