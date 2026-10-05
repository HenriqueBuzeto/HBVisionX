using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.DTOs;
using OticaSaas.Application.Queries.Conventions;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Handlers.Conventions;

public class ListConventionsHandler : IQueryHandler<ListConventionsQuery, Result<PagedResult<ConventionDto>>>
{
    private readonly ConventionRepository _repository;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<ListConventionsHandler> _logger;

    public ListConventionsHandler(
        ConventionRepository repository,
        ICurrentTenant currentTenant,
        ILogger<ListConventionsHandler> logger)
    {
        _repository = repository;
        _currentTenant = currentTenant;
        _logger = logger;
    }

    public async Task<Result<PagedResult<ConventionDto>>> Handle(ListConventionsQuery request, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<PagedResult<ConventionDto>>.Failure("Tenant não autenticado");
        }

        var tenantId = _currentTenant.TenantId!.Value;

        var conventions = await _repository.ListAsync(tenantId, request.Search, request.ActiveOnly, cancellationToken);
        var totalCount = await _repository.CountAsync(tenantId, request.Search, request.ActiveOnly, cancellationToken);

        var dtos = conventions.Select(c => new ConventionDto
        {
            Id = c.Id,
            Name = c.Name,
            Code = c.Code,
            Description = c.Description,
            DefaultDiscountPercentage = c.DefaultDiscountPercentage,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        }).ToList();

        var pagedResult = new PagedResult<ConventionDto>
        {
            Items = dtos,
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        };

        _logger.LogInformation("Listed {Count} conventions for tenant {TenantId}", totalCount, tenantId);

        return Result<PagedResult<ConventionDto>>.Success(pagedResult);
    }
}
