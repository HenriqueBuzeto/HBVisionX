using FluentValidation;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerTags.Commands;
using OticaSaas.Application.Modules.CustomerTags.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.CustomerTags.Handlers;

public class CreateCustomerTagCommandHandler : ICommandHandler<CreateCustomerTagCommand, Result<Guid>>
{
    private readonly IValidator<CreateCustomerTagCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly CustomerTagRepository _repository;
    private readonly ILogger<CreateCustomerTagCommandHandler> _logger;

    public CreateCustomerTagCommandHandler(
        IValidator<CreateCustomerTagCommand> validator,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        CustomerTagRepository repository,
        ILogger<CreateCustomerTagCommandHandler> logger)
    {
        _validator = validator;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CreateCustomerTagCommand command, CancellationToken cancellationToken)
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

        if (await _repository.ExistsByNameAsync(_currentTenant.TenantId!.Value, command.Tag.Name, cancellationToken))
        {
            return Result<Guid>.Failure("Já existe uma tag com este nome");
        }

        var tag = new CustomerTag
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.TenantId!.Value,
            Name = command.Tag.Name,
            Color = command.Tag.Color,
            Description = command.Tag.Description,
            IsActive = command.Tag.IsActive,
            Order = command.Tag.Order,
            CreatedBy = _currentUser.UserId!.Value,
            CreatedAt = DateTime.UtcNow
        };

        _repository.Add(tag);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "CustomerTags.Create - TenantId: {TenantId}, UserId: {UserId}, EntityId: {EntityId}, ExecutionTime: {ExecutionTime}, Success: true",
            _currentTenant.TenantId,
            _currentUser.UserId,
            tag.Id,
            DateTime.UtcNow);
        return Result<Guid>.Success(tag.Id);
    }
}
