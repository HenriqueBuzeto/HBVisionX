using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerGroups.DTOs;
using OticaSaas.Application.Modules.CustomerGroups.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.CustomerGroups.Handlers;

public class ListCustomerGroupsQueryHandler : IQueryHandler<ListCustomerGroupsQuery, Result<PagedResult<CustomerGroupDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly CustomerGroupRepository _repository;
    private readonly ILogger<ListCustomerGroupsQueryHandler> _logger;

    public ListCustomerGroupsQueryHandler(
        ICurrentTenant currentTenant,
        CustomerGroupRepository repository,
        ILogger<ListCustomerGroupsQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PagedResult<CustomerGroupDto>>> Handle(ListCustomerGroupsQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<PagedResult<CustomerGroupDto>>.Failure("Tenant não autenticado");
        }

        var customerGroups = await _repository.ListAsync(
            _currentTenant.TenantId!.Value,
            query.Search,
            query.ActiveOnly,
            cancellationToken);

        var totalCount = await _repository.CountAsync(
            _currentTenant.TenantId!.Value,
            query.Search,
            query.ActiveOnly,
            cancellationToken);

        var items = customerGroups.Select(cg => new CustomerGroupDto
        {
            Id = cg.Id,
            Name = cg.Name,
            Description = cg.Description,
            DefaultDiscountPercentage = cg.DefaultDiscountPercentage,
            IsActive = cg.IsActive,
            CreatedAt = cg.CreatedAt,
            UpdatedAt = cg.UpdatedAt
        }).ToList();

        var pagedResult = new PagedResult<CustomerGroupDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };

        _logger.LogInformation("Grupos de clientes listados: {Count} - TenantId: {TenantId}",
            items.Count, _currentTenant.TenantId!.Value);

        return Result<PagedResult<CustomerGroupDto>>.Success(pagedResult);
    }
}
