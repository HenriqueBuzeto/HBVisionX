using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Origins.DTOs;
using OticaSaas.Application.Modules.Origins.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Origins.Handlers;

public class ListOriginsQueryHandler : IQueryHandler<ListOriginsQuery, Result<PagedResult<OriginDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly OriginRepository _repository;
    private readonly ILogger<ListOriginsQueryHandler> _logger;

    public ListOriginsQueryHandler(
        ICurrentTenant currentTenant,
        OriginRepository repository,
        ILogger<ListOriginsQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PagedResult<OriginDto>>> Handle(ListOriginsQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<PagedResult<OriginDto>>.Failure("Tenant não autenticado");
        }

        var origins = await _repository.ListAsync(
            _currentTenant.TenantId!.Value,
            query.Search,
            query.ActiveOnly,
            cancellationToken);

        var totalCount = await _repository.CountAsync(
            _currentTenant.TenantId!.Value,
            query.Search,
            query.ActiveOnly,
            cancellationToken);

        var items = origins.Select(o => new OriginDto
        {
            Id = o.Id,
            Name = o.Name,
            Description = o.Description,
            IsActive = o.IsActive,
            CreatedAt = o.CreatedAt,
            UpdatedAt = o.UpdatedAt
        }).ToList();

        var pagedResult = new PagedResult<OriginDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };

        _logger.LogInformation("Origens listadas: {Count} - TenantId: {TenantId}",
            items.Count, _currentTenant.TenantId!.Value);

        return Result<PagedResult<OriginDto>>.Success(pagedResult);
    }
}
