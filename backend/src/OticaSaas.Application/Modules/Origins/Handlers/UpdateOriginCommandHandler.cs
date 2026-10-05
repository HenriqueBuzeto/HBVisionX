using FluentValidation;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Origins.Commands;
using OticaSaas.Application.Modules.Origins.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Origins.Handlers;

public class UpdateOriginCommandHandler : ICommandHandler<UpdateOriginCommand, Result>
{
    private readonly IValidator<UpdateOriginCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly OriginRepository _repository;
    private readonly ILogger<UpdateOriginCommandHandler> _logger;

    public UpdateOriginCommandHandler(
        IValidator<UpdateOriginCommand> validator,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        OriginRepository repository,
        ILogger<UpdateOriginCommandHandler> logger)
    {
        _validator = validator;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result> Handle(UpdateOriginCommand command, CancellationToken cancellationToken)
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

        var origin = await _repository.GetByIdAsync(command.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (origin == null)
        {
            return Result.Failure("Origem não encontrada");
        }

        if (await _repository.ExistsByNameAsync(_currentTenant.TenantId!.Value,
            command.Origin.Name, command.Id, cancellationToken))
        {
            return Result.Failure("Já existe uma origem com este nome");
        }

        origin.Name = command.Origin.Name;
        origin.Description = command.Origin.Description;
        origin.IsActive = command.Origin.IsActive;
        origin.UpdatedBy = _currentUser.UserId!.Value;
        origin.UpdatedAt = DateTime.UtcNow;

        _repository.Update(origin);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Origem atualizada: {OriginId} - {OriginName} - TenantId: {TenantId} - UserId: {UserId}",
            origin.Id, origin.Name, origin.TenantId, origin.UpdatedBy);

        return Result.Success();
    }
}
