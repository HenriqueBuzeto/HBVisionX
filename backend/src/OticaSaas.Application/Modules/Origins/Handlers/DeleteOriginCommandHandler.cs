using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Origins.Commands;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Origins.Handlers;

public class DeleteOriginCommandHandler : ICommandHandler<DeleteOriginCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly OriginRepository _repository;
    private readonly ILogger<DeleteOriginCommandHandler> _logger;

    public DeleteOriginCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        OriginRepository repository,
        ILogger<DeleteOriginCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteOriginCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result.Failure("Tenant não autenticado");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure("Usuário não autenticado");
        }

        var origin = await _repository.GetByIdAsync(command.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (origin == null)
        {
            return Result.Failure("Origem não encontrada");
        }

        origin.IsDeleted = true;
        origin.DeletedAt = DateTime.UtcNow;
        origin.DeletedBy = _currentUser.UserId!.Value;

        _repository.Delete(origin);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Origem excluída: {OriginId} - {OriginName} - TenantId: {TenantId} - UserId: {UserId}",
            origin.Id, origin.Name, origin.TenantId, origin.DeletedBy);

        return Result.Success();
    }
}
