using Microsoft.Extensions.Logging;
using OticaSaas.Application.Commands.Conventions;
using OticaSaas.Application.Common;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Handlers.Conventions;

public class UpdateConventionHandler : ICommandHandler<UpdateConventionCommand>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ConventionRepository _repository;
    private readonly ILogger<UpdateConventionHandler> _logger;

    public UpdateConventionHandler(
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ConventionRepository repository,
        ILogger<UpdateConventionHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result> Handle(UpdateConventionCommand request, CancellationToken cancellationToken)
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

        if (await _repository.ExistsByNameAsync(tenantId, request.Dto.Name, request.Id, cancellationToken))
        {
            _logger.LogWarning("Convention with name {Name} already exists for tenant {TenantId}", request.Dto.Name, tenantId);
            return Result.Failure("Já existe um convênio com este nome");
        }

        if (!string.IsNullOrWhiteSpace(request.Dto.Code) && 
            await _repository.ExistsByCodeAsync(tenantId, request.Dto.Code, request.Id, cancellationToken))
        {
            _logger.LogWarning("Convention with code {Code} already exists for tenant {TenantId}", request.Dto.Code, tenantId);
            return Result.Failure("Já existe um convênio com este código");
        }

        convention.Name = request.Dto.Name;
        convention.Code = request.Dto.Code;
        convention.Description = request.Dto.Description;
        convention.DefaultDiscountPercentage = request.Dto.DefaultDiscountPercentage;
        convention.IsActive = request.Dto.IsActive;
        convention.UpdatedBy = userId;
        convention.UpdatedAt = DateTime.UtcNow;

        _repository.Update(convention);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Convention {ConventionId} updated successfully for tenant {TenantId} by user {UserId}", 
            convention.Id, tenantId, userId);

        return Result.Success();
    }
}
