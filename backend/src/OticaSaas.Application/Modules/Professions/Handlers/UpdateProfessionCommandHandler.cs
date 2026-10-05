using FluentValidation;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Professions.Commands;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Professions.Handlers;

public class UpdateProfessionCommandHandler : ICommandHandler<UpdateProfessionCommand, Result>
{
    private readonly IValidator<UpdateProfessionCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ProfessionRepository _repository;
    private readonly ILogger<UpdateProfessionCommandHandler> _logger;

    public UpdateProfessionCommandHandler(
        IValidator<UpdateProfessionCommand> validator,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ProfessionRepository repository,
        ILogger<UpdateProfessionCommandHandler> logger)
    {
        _validator = validator;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result> Handle(UpdateProfessionCommand command, CancellationToken cancellationToken)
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

        var profession = await _repository.GetByIdAsync(command.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (profession is null)
        {
            return Result.Failure("Profissão não encontrada");
        }

        if (await _repository.ExistsByNameAsync(_currentTenant.TenantId.Value, command.Profession.Name, command.Id, cancellationToken))
        {
            return Result.Failure("Já existe uma profissão com este nome");
        }

        profession.Name = command.Profession.Name;
        profession.Description = command.Profession.Description;
        profession.IsActive = command.Profession.IsActive;
        profession.UpdatedBy = _currentUser.UserId!.Value;
        profession.UpdatedAt = DateTime.UtcNow;

        _repository.Update(profession);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Professions.Update - TenantId: {TenantId}, UserId: {UserId}, EntityId: {EntityId}, ExecutionTime: {ExecutionTime}, Success: true",
            _currentTenant.TenantId,
            _currentUser.UserId,
            profession.Id,
            DateTime.UtcNow);
        return Result.Success();
    }
}
