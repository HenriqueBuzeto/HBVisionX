using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Professions.DTOs;
using OticaSaas.Application.Modules.Professions.Queries;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Professions.Handlers;

public class GetProfessionByIdQueryHandler : IQueryHandler<GetProfessionByIdQuery, Result<ProfessionDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ProfessionRepository _repository;
    private readonly ILogger<GetProfessionByIdQueryHandler> _logger;

    public GetProfessionByIdQueryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ProfessionRepository repository,
        ILogger<GetProfessionByIdQueryHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<ProfessionDto>> Handle(GetProfessionByIdQuery query, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result<ProfessionDto>.Failure("Tenant não autenticado");
        }

        var profession = await _repository.GetByIdAsync(query.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (profession is null)
        {
            return Result<ProfessionDto>.Failure("Profissão não encontrada");
        }

        var dto = new ProfessionDto
        {
            Id = profession.Id,
            Name = profession.Name,
            Description = profession.Description,
            IsActive = profession.IsActive,
            CreatedAt = profession.CreatedAt,
            UpdatedAt = profession.UpdatedAt
        };

        _logger.LogInformation(
            "Professions.GetById - TenantId: {TenantId}, UserId: {UserId}, EntityId: {EntityId}, ExecutionTime: {ExecutionTime}, Success: true",
            _currentTenant.TenantId,
            _currentUser.UserId,
            profession.Id,
            DateTime.UtcNow);

        return Result<ProfessionDto>.Success(dto);
    }
}
