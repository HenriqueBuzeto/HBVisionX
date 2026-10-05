using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.DTOs;
using OticaSaas.Application.Modules.Branches.Queries;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Branches.Handlers;

public class GetSettingsEffectiveQueryHandler : IQueryHandler<GetSettingsEffectiveQuery, Result<SettingsEffectiveDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly BranchRepository _repository;

    public GetSettingsEffectiveQueryHandler(ICurrentTenant currentTenant, BranchRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<SettingsEffectiveDto>> Handle(GetSettingsEffectiveQuery query, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var branches = await _repository.GetByTenantIdAsync(tenantId, cancellationToken);

        var branchListItems = branches.Select(b => new BranchListItemDto
        {
            Id = b.Id,
            Name = b.Name,
            Code = b.Code
        }).ToList();

        var dto = new SettingsEffectiveDto
        {
            Branches = branchListItems
        };

        return Result<SettingsEffectiveDto>.Success(dto);
    }
}
