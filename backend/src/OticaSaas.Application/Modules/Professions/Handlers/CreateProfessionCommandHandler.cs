using FluentValidation;
using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Professions.Commands;
using OticaSaas.Application.Modules.Professions.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Professions.Handlers;

public class CreateProfessionCommandHandler : ICommandHandler<CreateProfessionCommand, Result<Guid>>
{
    private readonly IValidator<CreateProfessionCommand> _validator;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ProfessionRepository _repository;
    private readonly ILogger<CreateProfessionCommandHandler> _logger;

    public CreateProfessionCommandHandler(
        IValidator<CreateProfessionCommand> validator,
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ProfessionRepository repository,
        ILogger<CreateProfessionCommandHandler> logger)
    {
        _validator = validator;
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CreateProfessionCommand command, CancellationToken cancellationToken)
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

        if (await _repository.ExistsByNameAsync(_currentTenant.TenantId!.Value, command.Profession.Name, cancellationToken))
        {
            return Result<Guid>.Failure("Já existe uma profissão com este nome");
        }

        var profession = new Profession
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.TenantId!.Value,
            Name = command.Profession.Name,
            Description = command.Profession.Description,
            IsActive = command.Profession.IsActive,
            CreatedBy = _currentUser.UserId!.Value,
            CreatedAt = DateTime.UtcNow
        };

        _repository.Add(profession);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Professions.Create - TenantId: {TenantId}, UserId: {UserId}, EntityId: {EntityId}, ExecutionTime: {ExecutionTime}, Success: true",
            _currentTenant.TenantId,
            _currentUser.UserId,
            profession.Id,
            DateTime.UtcNow);
        return Result<Guid>.Success(profession.Id);
    }
}
