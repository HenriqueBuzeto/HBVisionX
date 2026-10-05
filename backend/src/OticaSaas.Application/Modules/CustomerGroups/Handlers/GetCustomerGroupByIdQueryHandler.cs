using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerGroups.DTOs;
using OticaSaas.Application.Modules.CustomerGroups.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.CustomerGroups.Handlers;

public class GetCustomerGroupByIdQueryHandler : IQueryHandler<GetCustomerGroupByIdQuery, Result<CustomerGroupDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly CustomerGroupRepository _repository;
    private readonly ILogger<GetCustomerGroupByIdQueryHandler> _logger;

    public GetCustomerGroupByIdQueryHandler(
        ICurrentTenant currentTenant,
        CustomerGroupRepository repository,
        ILogger<GetCustomerGroupByIdQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<CustomerGroupDto>> Handle(GetCustomerGroupByIdQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<CustomerGroupDto>.Failure("Tenant não autenticado");
        }

        var customerGroup = await _repository.GetByIdAsync(query.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (customerGroup == null)
        {
            return Result<CustomerGroupDto>.Failure("Grupo de clientes não encontrado");
        }

        var dto = new CustomerGroupDto
        {
            Id = customerGroup.Id,
            Name = customerGroup.Name,
            Description = customerGroup.Description,
            DefaultDiscountPercentage = customerGroup.DefaultDiscountPercentage,
            IsActive = customerGroup.IsActive,
            CreatedAt = customerGroup.CreatedAt,
            UpdatedAt = customerGroup.UpdatedAt
        };

        _logger.LogInformation("Grupo de clientes consultado: {CustomerGroupId} - {CustomerGroupName} - TenantId: {TenantId}",
            customerGroup.Id, customerGroup.Name, customerGroup.TenantId);

        return Result<CustomerGroupDto>.Success(dto);
    }
}
