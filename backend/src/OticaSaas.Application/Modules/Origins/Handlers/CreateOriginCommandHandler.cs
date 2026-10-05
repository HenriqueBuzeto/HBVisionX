using FluentValidation;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Origins.Commands;
using OticaSaas.Application.Modules.Origins.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Origins.Handlers;

public class CreateOriginCommandHandler : ICommandHandler<CreateOriginCommand, Result<Guid>>
{
    private readonly IValidator<CreateOriginCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly OriginRepository _repository;
    private readonly ILogger<CreateOriginCommandHandler> _logger;

    public CreateOriginCommandHandler(
        IValidator<CreateOriginCommand> validator,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        OriginRepository repository,
        ILogger<CreateOriginCommandHandler> logger)
    {
        _validator = validator;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CreateOriginCommand command, CancellationToken cancellationToken)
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
            command.Origin.Name, cancellationToken))
        {
            return Result<Guid>.Failure("Já existe uma origem com este nome");
        }

        var origin = new Origin
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.TenantId!.Value,
            Name = command.Origin.Name,
            Description = command.Origin.Description,
            IsActive = command.Origin.IsActive,
            CreatedBy = _currentUser.UserId!.Value,
            CreatedAt = DateTime.UtcNow
        };

        _repository.Add(origin);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Origem criada: {OriginId} - {OriginName} - TenantId: {TenantId} - UserId: {UserId}",
            origin.Id, origin.Name, origin.TenantId, origin.CreatedBy);

        return Result<Guid>.Success(origin.Id);
    }
}
