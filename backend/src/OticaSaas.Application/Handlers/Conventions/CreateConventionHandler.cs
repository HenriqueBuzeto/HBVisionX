using Microsoft.Extensions.Logging;
using OticaSaas.Application.Commands.Conventions;
using OticaSaas.Application.Common;
using OticaSaas.Application.DTOs;
using OticaSaas.Domain.Common;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Handlers.Conventions;

public class CreateConventionHandler : ICommandHandler<CreateConventionCommand, Result<Guid>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ConventionRepository _repository;
    private readonly ILogger<CreateConventionHandler> _logger;

    public CreateConventionHandler(
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ConventionRepository repository,
        ILogger<CreateConventionHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<Guid>> Handle(CreateConventionCommand request, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<Guid>.Failure("Tenant não autenticado");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result<Guid>.Failure("Usuário não autenticado");
        }

        var tenantId = _currentTenant.TenantId!.Value;
        var userId = _currentUser.UserId!.Value;

        if (await _repository.ExistsByNameAsync(tenantId, request.Name, cancellationToken))
        {
            _logger.LogWarning("Convention with name {Name} already exists for tenant {TenantId}", request.Name, tenantId);
            return Result<Guid>.Failure("Já existe um convênio com este nome");
        }

        if (!string.IsNullOrWhiteSpace(request.Code) && 
            await _repository.ExistsByCodeAsync(tenantId, request.Code, cancellationToken))
        {
            _logger.LogWarning("Convention with code {Code} already exists for tenant {TenantId}", request.Code, tenantId);
            return Result<Guid>.Failure("Já existe um convênio com este código");
        }

        var convention = new Convention
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Code = request.Code,
            Description = request.Description,
            DefaultDiscountPercentage = request.DefaultDiscountPercentage,
            IsActive = request.IsActive,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedBy = userId,
            UpdatedAt = DateTime.UtcNow
        };

        _repository.Add(convention);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Convention {ConventionId} created successfully for tenant {TenantId} by user {UserId}", 
            convention.Id, tenantId, userId);

        return Result<Guid>.Success(convention.Id);
    }
}
