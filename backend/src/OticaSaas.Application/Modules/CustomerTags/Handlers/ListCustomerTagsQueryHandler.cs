using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerTags.DTOs;
using OticaSaas.Application.Modules.CustomerTags.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.CustomerTags.Handlers;

public class ListCustomerTagsQueryHandler : IQueryHandler<ListCustomerTagsQuery, Result<PagedResult<CustomerTagDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly CustomerTagRepository _repository;
    private readonly ILogger<ListCustomerTagsQueryHandler> _logger;

    public ListCustomerTagsQueryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        CustomerTagRepository repository,
        ILogger<ListCustomerTagsQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PagedResult<CustomerTagDto>>> Handle(ListCustomerTagsQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<PagedResult<CustomerTagDto>>.Failure("Tenant não autenticado");
        }

        var totalCount = await _repository.CountAsync(_currentTenant.TenantId!.Value, query.Search, query.ActiveOnly, cancellationToken);
        var tags = await _repository.ListAsync(_currentTenant.TenantId.Value, query.Search, query.ActiveOnly, cancellationToken);

        var pagedTags = tags
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(tag => new CustomerTagDto
            {
                Id = tag.Id,
                Name = tag.Name,
                Color = tag.Color,
                Description = tag.Description,
                IsActive = tag.IsActive,
                Order = tag.Order,
                CreatedAt = tag.CreatedAt,
                UpdatedAt = tag.UpdatedAt
            })
            .ToList();

        var pagedResult = new PagedResult<CustomerTagDto>
        {
            Items = pagedTags,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };

        _logger.LogInformation(
            "CustomerTags.List - TenantId: {TenantId}, UserId: {UserId}, ExecutionTime: {ExecutionTime}, Success: true, TotalCount: {TotalCount}",
            _currentTenant.TenantId,
            _currentUser.UserId,
            DateTime.UtcNow,
            totalCount);

        return Result<PagedResult<CustomerTagDto>>.Success(pagedResult);
    }
}
