using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Stock.DTOs;
using OticaSaas.Application.Modules.Stock.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Stock.Handlers;

public class ListStockMovementsQueryHandler : IQueryHandler<ListStockMovementsQuery, Result<PagedResult<StockMovementDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly StockRepository _repository;
    private readonly ILogger<ListStockMovementsQueryHandler> _logger;

    public ListStockMovementsQueryHandler(
        ICurrentTenant currentTenant,
        StockRepository repository,
        ILogger<ListStockMovementsQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PagedResult<StockMovementDto>>> Handle(ListStockMovementsQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<PagedResult<StockMovementDto>>.Failure("Tenant não autenticado");
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 ? 20 : query.PageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var movements = await _repository.ListMovementsAsync(
            _currentTenant.TenantId!.Value,
            query.BranchId,
            query.ProductId,
            query.MovementType,
            query.StartDate,
            query.EndDate,
            page,
            pageSize,
            cancellationToken);

        var total = await _repository.CountMovementsAsync(
            _currentTenant.TenantId.Value,
            query.BranchId,
            query.ProductId,
            query.MovementType,
            query.StartDate,
            query.EndDate,
            cancellationToken);

        var items = movements.Select(sm => new StockMovementDto
        {
            Id = sm.Id,
            TenantId = sm.TenantId,
            BranchId = sm.BranchId,
            ProductId = sm.ProductId,
            BranchName = sm.Branch?.Name,
            ProductName = sm.Product?.Name ?? string.Empty,
            Sku = sm.Product?.Sku,
            QuantityDelta = sm.PhysicalDelta,
            QuantityBefore = sm.PhysicalBefore,
            QuantityAfter = sm.PhysicalAfter,
            MovementType = sm.MovementType,
            ReferenceType = sm.ReferenceType,
            ReferenceId = sm.ReferenceId,
            Reason = sm.Reason ?? sm.Reason,
            Notes = sm.Notes,
            UserId = sm.UserId,
            Status = sm.Status,
            CreatedAt = sm.CreatedAt,
            UpdatedAt = sm.UpdatedAt
        }).ToList();

        var pagedResult = new PagedResult<StockMovementDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };

        _logger.LogInformation("Listagem de movimentações de estoque - TenantId: {TenantId} - BranchId: {BranchId} - ProductId: {ProductId} - MovementType: {MovementType} - Page: {Page} - PageSize: {PageSize} - Total: {Total}",
            _currentTenant.TenantId, query.BranchId, query.ProductId, query.MovementType, page, pageSize, total);

        return Result<PagedResult<StockMovementDto>>.Success(pagedResult);
    }
}
