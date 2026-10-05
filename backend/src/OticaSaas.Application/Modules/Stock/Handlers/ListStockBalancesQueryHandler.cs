using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Stock.DTOs;
using OticaSaas.Application.Modules.Stock.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Stock.Handlers;

public class ListStockBalancesQueryHandler : IQueryHandler<ListStockBalancesQuery, Result<PagedResult<StockBalanceDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly StockRepository _repository;
    private readonly ILogger<ListStockBalancesQueryHandler> _logger;

    public ListStockBalancesQueryHandler(
        ICurrentTenant currentTenant,
        StockRepository repository,
        ILogger<ListStockBalancesQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PagedResult<StockBalanceDto>>> Handle(ListStockBalancesQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<PagedResult<StockBalanceDto>>.Failure("Tenant não autenticado");
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 ? 20 : query.PageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var balances = await _repository.ListBalancesAsync(
            _currentTenant.TenantId!.Value,
            query.BranchId,
            query.ProductId,
            query.SearchQuery,
            page,
            pageSize,
            cancellationToken);

        var total = await _repository.CountBalancesAsync(
            _currentTenant.TenantId.Value,
            query.BranchId,
            query.ProductId,
            query.SearchQuery,
            cancellationToken);

        var items = balances.Select(sb => new StockBalanceDto
        {
            Id = sb.Id,
            TenantId = sb.TenantId,
            BranchId = sb.BranchId,
            ProductId = sb.ProductId,
            BranchName = sb.Branch?.Name,
            ProductName = sb.Product?.Name ?? string.Empty,
            Sku = sb.Product?.Sku,
            PhysicalQty = sb.PhysicalQuantity,
            ReservedQty = sb.ReservedQuantity,
            InTransferQty = sb.LegacyInTransferQuantity,
            InConditionalQty = sb.LegacyInConditionalQuantity,
            BlockedQty = sb.BlockedQuantity,
            ConsignedQty = sb.LegacyConsignedQuantity,
            AvailableQty = sb.PhysicalQuantity - sb.ReservedQuantity - sb.BlockedQuantity - sb.QuarantineQuantity,
            Status = sb.Status,
            CreatedAt = sb.CreatedAt,
            UpdatedAt = sb.UpdatedAt
        }).ToList();

        var pagedResult = new PagedResult<StockBalanceDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };

        _logger.LogInformation("Listagem de saldos de estoque - TenantId: {TenantId} - BranchId: {BranchId} - ProductId: {ProductId} - Page: {Page} - PageSize: {PageSize} - Total: {Total}",
            _currentTenant.TenantId, query.BranchId, query.ProductId, page, pageSize, total);

        return Result<PagedResult<StockBalanceDto>>.Success(pagedResult);
    }
}
