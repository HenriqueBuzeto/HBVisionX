using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Professions.DTOs;
using OticaSaas.Application.Modules.Professions.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Professions.Handlers;

public class ListProfessionsQueryHandler : IQueryHandler<ListProfessionsQuery, Result<PagedResult<ProfessionDto>>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ProfessionRepository _repository;
    private readonly ILogger<ListProfessionsQueryHandler> _logger;

    public ListProfessionsQueryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ProfessionRepository repository,
        ILogger<ListProfessionsQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<PagedResult<ProfessionDto>>> Handle(ListProfessionsQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<PagedResult<ProfessionDto>>.Failure("Tenant não autenticado");
        }

        var totalCount = await _repository.CountAsync(_currentTenant.TenantId!.Value, query.Search, query.ActiveOnly, cancellationToken);
        var professions = await _repository.ListAsync(_currentTenant.TenantId.Value, query.Search, query.ActiveOnly, cancellationToken);

        var pagedProfessions = professions
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(profession => new ProfessionDto
            {
                Id = profession.Id,
                Name = profession.Name,
                Description = profession.Description,
                IsActive = profession.IsActive,
                CreatedAt = profession.CreatedAt,
                UpdatedAt = profession.UpdatedAt
            })
            .ToList();

        var pagedResult = new PagedResult<ProfessionDto>
        {
            Items = pagedProfessions,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };

        _logger.LogInformation(
            "Professions.List - TenantId: {TenantId}, UserId: {UserId}, ExecutionTime: {ExecutionTime}, Success: true, TotalCount: {TotalCount}",
            _currentTenant.TenantId,
            _currentUser.UserId,
            DateTime.UtcNow,
            totalCount);

        return Result<PagedResult<ProfessionDto>>.Success(pagedResult);
    }
}
