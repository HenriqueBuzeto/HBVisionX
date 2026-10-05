using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Application.Modules.Sales.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Sales.Handlers;

public class ListSaleItemsQueryHandler : IQueryHandler<ListSaleItemsQuery, Result<List<SaleItemDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly SalesRepository _repository;
    private readonly ILogger<ListSaleItemsQueryHandler> _logger;

    public ListSaleItemsQueryHandler(
        ICurrentTenant currentTenant,
        SalesRepository repository,
        ILogger<ListSaleItemsQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<List<SaleItemDto>>> Handle(ListSaleItemsQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
            return Result<List<SaleItemDto>>.Failure("Tenant não autenticado");

        var items = await _repository.ListItemsAsync(query.SaleId, _currentTenant.TenantId!.Value, cancellationToken);

        var dtoList = items.Select(si => new SaleItemDto
        {
            Id = si.Id,
            TenantId = si.TenantId,
            SaleId = si.SaleId,
            BranchId = si.BranchId,
            ProductId = si.ProductId,
            Description = si.Description,
            Quantity = si.Quantity,
            UnitPrice = si.UnitPrice,
            LineTotal = si.LineTotal,
            DiscountSource = si.DiscountSource,
            DiscountRuleId = si.DiscountRuleId,
            DiscountPercentage = si.DiscountPercentage,
            DiscountValue = si.DiscountValue,
            DiscountApprovedByUserId = si.DiscountApprovedByUserId,
            CreatedAt = si.CreatedAt,
            UpdatedAt = si.UpdatedAt,
            ProductName = si.Product?.Name,
            ProductSku = si.Product?.Sku
        }).ToList();

        _logger.LogInformation("Listagem de itens da venda - TenantId: {TenantId} - SaleId: {SaleId} - Count: {Count}",
            _currentTenant.TenantId, query.SaleId, dtoList.Count);

        return Result<List<SaleItemDto>>.Success(dtoList);
    }
}
