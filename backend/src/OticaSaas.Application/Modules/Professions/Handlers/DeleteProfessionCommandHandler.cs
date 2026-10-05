using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Professions.Commands;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Professions.Handlers;

public class DeleteProfessionCommandHandler : ICommandHandler<DeleteProfessionCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ProfessionRepository _repository;
    private readonly ILogger<DeleteProfessionCommandHandler> _logger;

    public DeleteProfessionCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ProfessionRepository repository,
        ILogger<DeleteProfessionCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteProfessionCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result.Failure("Tenant não autenticado");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure("Usuário não autenticado");
        }

        var profession = await _repository.GetByIdAsync(command.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (profession is null)
        {
            return Result.Failure("Profissão não encontrada");
        }

        // Soft delete
        profession.IsDeleted = true;
        profession.DeletedAt = DateTime.UtcNow;
        profession.DeletedBy = _currentUser.UserId!.Value;

        _repository.Update(profession);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Professions.Delete - TenantId: {TenantId}, UserId: {UserId}, EntityId: {EntityId}, ExecutionTime: {ExecutionTime}, Success: true",
            _currentTenant.TenantId,
            _currentUser.UserId,
            profession.Id,
            DateTime.UtcNow);
        return Result.Success();
    }
}
