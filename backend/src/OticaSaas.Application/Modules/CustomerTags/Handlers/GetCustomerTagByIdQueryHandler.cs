using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerTags.DTOs;
using OticaSaas.Application.Modules.CustomerTags.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.CustomerTags.Handlers;

public class GetCustomerTagByIdQueryHandler : IQueryHandler<GetCustomerTagByIdQuery, Result<CustomerTagDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly CustomerTagRepository _repository;
    private readonly ILogger<GetCustomerTagByIdQueryHandler> _logger;

    public GetCustomerTagByIdQueryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        CustomerTagRepository repository,
        ILogger<GetCustomerTagByIdQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<CustomerTagDto>> Handle(GetCustomerTagByIdQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<CustomerTagDto>.Failure("Tenant não autenticado");
        }

        var tag = await _repository.GetByIdAsync(query.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (tag is null)
        {
            return Result<CustomerTagDto>.Failure("Tag não encontrada");
        }

        var dto = new CustomerTagDto
        {
            Id = tag.Id,
            Name = tag.Name,
            Color = tag.Color,
            Description = tag.Description,
            IsActive = tag.IsActive,
            Order = tag.Order,
            CreatedAt = tag.CreatedAt,
            UpdatedAt = tag.UpdatedAt
        };

        _logger.LogInformation(
            "CustomerTags.GetById - TenantId: {TenantId}, UserId: {UserId}, EntityId: {EntityId}, ExecutionTime: {ExecutionTime}, Success: true",
            _currentTenant.TenantId,
            _currentUser.UserId,
            tag.Id,
            DateTime.UtcNow);

        return Result<CustomerTagDto>.Success(dto);
    }
}
