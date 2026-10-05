using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Origins.DTOs;
using OticaSaas.Application.Modules.Origins.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Origins.Handlers;

public class GetOriginByIdQueryHandler : IQueryHandler<GetOriginByIdQuery, Result<OriginDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly OriginRepository _repository;
    private readonly ILogger<GetOriginByIdQueryHandler> _logger;

    public GetOriginByIdQueryHandler(
        ICurrentTenant currentTenant,
        OriginRepository repository,
        ILogger<GetOriginByIdQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<OriginDto>> Handle(GetOriginByIdQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<OriginDto>.Failure("Tenant não autenticado");
        }

        var origin = await _repository.GetByIdAsync(query.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (origin == null)
        {
            return Result<OriginDto>.Failure("Origem não encontrada");
        }

        var dto = new OriginDto
        {
            Id = origin.Id,
            Name = origin.Name,
            Description = origin.Description,
            IsActive = origin.IsActive,
            CreatedAt = origin.CreatedAt,
            UpdatedAt = origin.UpdatedAt
        };

        _logger.LogInformation("Origem consultada: {OriginId} - {OriginName} - TenantId: {TenantId}",
            origin.Id, origin.Name, origin.TenantId);

        return Result<OriginDto>.Success(dto);
    }
}
