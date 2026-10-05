using Microsoft.Extensions.Logging;
using OticaSaas.Application.Commands.Conventions;
using OticaSaas.Application.Common;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Handlers.Conventions;

public class DeleteConventionHandler : ICommandHandler<DeleteConventionCommand>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ConventionRepository _repository;
    private readonly ILogger<DeleteConventionHandler> _logger;

    public DeleteConventionHandler(
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ConventionRepository repository,
        ILogger<DeleteConventionHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteConventionCommand request, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result.Failure("Tenant não autenticado");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure("Usuário não autenticado");
        }

        var tenantId = _currentTenant.TenantId!.Value;
        var userId = _currentUser.UserId!.Value;

        var convention = await _repository.GetByIdAsync(request.Id, tenantId, cancellationToken);
        if (convention == null)
        {
            _logger.LogWarning("Convention {ConventionId} not found for tenant {TenantId}", request.Id, tenantId);
            return Result.Failure("Convênio não encontrado");
        }

        convention.DeletedAt = DateTime.UtcNow;
        convention.UpdatedBy = userId;

        _repository.Update(convention);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Convention {ConventionId} deleted successfully for tenant {TenantId} by user {UserId}", 
            convention.Id, tenantId, userId);

        return Result.Success();
    }
}
