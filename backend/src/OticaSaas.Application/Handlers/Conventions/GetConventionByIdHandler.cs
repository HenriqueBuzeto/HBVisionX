using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.DTOs;
using OticaSaas.Application.Queries.Conventions;
using OticaSaas.Domain.Common;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Handlers.Conventions;

public class GetConventionByIdHandler : IQueryHandler<GetConventionByIdQuery, Result<ConventionDto>>
{
    private readonly ConventionRepository _repository;
    private readonly ICurrentTenant _currentTenant;
    private readonly ILogger<GetConventionByIdHandler> _logger;

    public GetConventionByIdHandler(
        ConventionRepository repository,
        ICurrentTenant currentTenant,
        ILogger<GetConventionByIdHandler> logger)
    {
        _repository = repository;
        _currentTenant = currentTenant;
        _logger = logger;
    }

    public async Task<Result<ConventionDto>> Handle(GetConventionByIdQuery request, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<ConventionDto>.Failure("Tenant não autenticado");
        }

        var tenantId = _currentTenant.TenantId!.Value;

        var convention = await _repository.GetByIdAsync(request.Id, tenantId, cancellationToken);
        if (convention == null)
        {
            _logger.LogWarning("Convention {ConventionId} not found for tenant {TenantId}", request.Id, tenantId);
            return Result<ConventionDto>.Failure("Convênio não encontrado");
        }

        var dto = new ConventionDto
        {
            Id = convention.Id,
            Name = convention.Name,
            Code = convention.Code,
            Description = convention.Description,
            DefaultDiscountPercentage = convention.DefaultDiscountPercentage,
            IsActive = convention.IsActive,
            CreatedAt = convention.CreatedAt,
            UpdatedAt = convention.UpdatedAt
        };

        _logger.LogInformation("Convention {ConventionId} retrieved successfully for tenant {TenantId}", request.Id, tenantId);

        return Result<ConventionDto>.Success(dto);
    }
}
