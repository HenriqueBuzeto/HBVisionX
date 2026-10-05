using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;
using OticaSaas.Application.Modules.Sales.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Sales.Handlers;

public class ListSalesQueryHandler : IQueryHandler<ListSalesQuery, Result<PagedResult<SaleDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly SalesRepository _repository;
    private readonly ILogger<ListSalesQueryHandler> _logger;

    public ListSalesQueryHandler(
        ICurrentTenant currentTenant,
        SalesRepository repository,
        ILogger<ListSalesQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PagedResult<SaleDto>>> Handle(ListSalesQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
            return Result<PagedResult<SaleDto>>.Failure("Tenant não autenticado");

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 ? 20 : query.PageSize;
        pageSize = pageSize > 100 ? 100 : pageSize;

        var sales = await _repository.ListAsync(
            _currentTenant.TenantId!.Value,
            query.BranchId,
            query.CustomerId,
            query.Status,
            query.StartDate,
            query.EndDate,
            page,
            pageSize,
            cancellationToken);

        var total = await _repository.CountAsync(
            _currentTenant.TenantId.Value,
            query.BranchId,
            query.CustomerId,
            query.Status,
            query.StartDate,
            query.EndDate,
            cancellationToken);

        var items = sales.Select(s => new SaleDto
        {
            Id = s.Id,
            TenantId = s.TenantId,
            BranchId = s.BranchId,
            CustomerId = s.CustomerId,
            DoctorId = s.DoctorId,
            SellerUserId = s.SellerUserId,
            SellerProfileId = s.SellerProfileId,
            CashSessionId = s.CashSessionId,
            SaleNumber = s.SaleNumber,
            Type = s.Type,
            Status = s.Status,
            SubtotalAmount = s.SubtotalAmount,
            DiscountAmount = s.DiscountAmount,
            TotalAmount = s.TotalAmount,
            Notes = s.Notes,
            SoldAt = s.SoldAt,
            CreatedAt = s.CreatedAt,
            UpdatedAt = s.UpdatedAt,
            BranchName = s.Branch?.Name,
            CustomerName = s.Customer?.Name,
            DoctorName = s.Doctor?.Name,
            SellerUserName = s.SellerUser?.Name,
            SellerProfileName = s.SellerProfile?.User?.Name
        }).ToList();

        var pagedResult = new PagedResult<SaleDto>
        {
            Items = items,
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };

        _logger.LogInformation("Listagem de vendas - TenantId: {TenantId} - BranchId: {BranchId} - CustomerId: {CustomerId} - Status: {Status} - Page: {Page} - PageSize: {PageSize} - Total: {Total}",
            _currentTenant.TenantId, query.BranchId, query.CustomerId, query.Status, page, pageSize, total);

        return Result<PagedResult<SaleDto>>.Success(pagedResult);
    }
}
