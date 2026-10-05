using FluentValidation;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerTags.Commands;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.CustomerTags.Handlers;

public class UpdateCustomerTagCommandHandler : ICommandHandler<UpdateCustomerTagCommand, Result>
{
    private readonly IValidator<UpdateCustomerTagCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly CustomerTagRepository _repository;
    private readonly ILogger<UpdateCustomerTagCommandHandler> _logger;

    public UpdateCustomerTagCommandHandler(
        IValidator<UpdateCustomerTagCommand> validator,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        CustomerTagRepository repository,
        ILogger<UpdateCustomerTagCommandHandler> logger)
    {
        _validator = validator;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result> Handle(UpdateCustomerTagCommand command, CancellationToken cancellationToken)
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

        var tag = await _repository.GetByIdAsync(command.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (tag is null)
        {
            return Result.Failure("Tag não encontrada");
        }

        if (await _repository.ExistsByNameAsync(_currentTenant.TenantId.Value, command.Tag.Name, command.Id, cancellationToken))
        {
            return Result.Failure("Já existe uma tag com este nome");
        }

        tag.Name = command.Tag.Name;
        tag.Color = command.Tag.Color;
        tag.Description = command.Tag.Description;
        tag.IsActive = command.Tag.IsActive;
        tag.Order = command.Tag.Order;
        tag.UpdatedBy = _currentUser.UserId!.Value;
        tag.UpdatedAt = DateTime.UtcNow;

        _repository.Update(tag);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "CustomerTags.Update - TenantId: {TenantId}, UserId: {UserId}, EntityId: {EntityId}, ExecutionTime: {ExecutionTime}, Success: true",
            _currentTenant.TenantId,
            _currentUser.UserId,
            tag.Id,
            DateTime.UtcNow);
        return Result.Success();
    }
}
