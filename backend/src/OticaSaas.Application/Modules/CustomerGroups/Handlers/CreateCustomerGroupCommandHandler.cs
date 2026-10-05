using FluentValidation;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerGroups.Commands;
using OticaSaas.Application.Modules.CustomerGroups.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.CustomerGroups.Handlers;

public class CreateCustomerGroupCommandHandler : ICommandHandler<CreateCustomerGroupCommand, Result<Guid>>
{
    private readonly IValidator<CreateCustomerGroupCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly CustomerGroupRepository _repository;
    private readonly ILogger<CreateCustomerGroupCommandHandler> _logger;

    public CreateCustomerGroupCommandHandler(
        IValidator<CreateCustomerGroupCommand> validator,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        CustomerGroupRepository repository,
        ILogger<CreateCustomerGroupCommandHandler> logger)
    {
        _validator = validator;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CreateCustomerGroupCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<Guid>.Failure("Tenant não autenticado");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result<Guid>.Failure("Usuário não autenticado");
        }

        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result<Guid>.Failure(validationResult.Errors.Select(e => e.ErrorMessage).ToList());
        }

        if (await _repository.ExistsByNameAsync(_currentTenant.TenantId!.Value,
            command.CustomerGroup.Name, cancellationToken))
        {
            return Result<Guid>.Failure("Já existe um grupo de clientes com este nome");
        }

        var customerGroup = new CustomerGroup
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.TenantId!.Value,
            Name = command.CustomerGroup.Name,
            Description = command.CustomerGroup.Description,
            DefaultDiscountPercentage = command.CustomerGroup.DefaultDiscountPercentage,
            IsActive = command.CustomerGroup.IsActive,
            CreatedBy = _currentUser.UserId!.Value,
            CreatedAt = DateTime.UtcNow
        };

        _repository.Add(customerGroup);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Grupo de clientes criado: {CustomerGroupId} - {CustomerGroupName} - TenantId: {TenantId} - UserId: {UserId}",
            customerGroup.Id, customerGroup.Name, customerGroup.TenantId, customerGroup.CreatedBy);

        return Result<Guid>.Success(customerGroup.Id);
    }
}
