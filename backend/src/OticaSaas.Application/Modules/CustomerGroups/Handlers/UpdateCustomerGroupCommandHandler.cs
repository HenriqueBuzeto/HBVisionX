using FluentValidation;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerGroups.Commands;
using OticaSaas.Application.Modules.CustomerGroups.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.CustomerGroups.Handlers;

public class UpdateCustomerGroupCommandHandler : ICommandHandler<UpdateCustomerGroupCommand, Result>
{
    private readonly IValidator<UpdateCustomerGroupCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly CustomerGroupRepository _repository;
    private readonly ILogger<UpdateCustomerGroupCommandHandler> _logger;

    public UpdateCustomerGroupCommandHandler(
        IValidator<UpdateCustomerGroupCommand> validator,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        CustomerGroupRepository repository,
        ILogger<UpdateCustomerGroupCommandHandler> logger)
    {
        _validator = validator;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result> Handle(UpdateCustomerGroupCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result.Failure("Tenant não autenticado");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure("Usuário não autenticado");
        }

        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result.Failure(validationResult.Errors.Select(e => e.ErrorMessage).ToList());
        }

        var customerGroup = await _repository.GetByIdAsync(command.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (customerGroup == null)
        {
            return Result.Failure("Grupo de clientes não encontrado");
        }

        if (await _repository.ExistsByNameAsync(_currentTenant.TenantId!.Value,
            command.CustomerGroup.Name, command.Id, cancellationToken))
        {
            return Result.Failure("Já existe um grupo de clientes com este nome");
        }

        customerGroup.Name = command.CustomerGroup.Name;
        customerGroup.Description = command.CustomerGroup.Description;
        customerGroup.DefaultDiscountPercentage = command.CustomerGroup.DefaultDiscountPercentage;
        customerGroup.IsActive = command.CustomerGroup.IsActive;
        customerGroup.UpdatedBy = _currentUser.UserId!.Value;
        customerGroup.UpdatedAt = DateTime.UtcNow;

        _repository.Update(customerGroup);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Grupo de clientes atualizado: {CustomerGroupId} - {CustomerGroupName} - TenantId: {TenantId} - UserId: {UserId}",
            customerGroup.Id, customerGroup.Name, customerGroup.TenantId, customerGroup.UpdatedBy);

        return Result.Success();
    }
}
