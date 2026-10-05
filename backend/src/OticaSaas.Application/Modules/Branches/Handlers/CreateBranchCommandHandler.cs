using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.Commands;
using OticaSaas.Application.Modules.Branches.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Branches.Handlers;

public class CreateBranchCommandHandler : ICommandHandler<CreateBranchCommand, Result<BranchDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly BranchRepository _repository;

    public CreateBranchCommandHandler(ICurrentTenant currentTenant, BranchRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<BranchDto>> Handle(CreateBranchCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var request = command.Request;

        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = request.Name,
            Code = request.Code,
            Cnpj = request.Cnpj,
            Address = request.Address,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await _repository.AddAsync(branch, cancellationToken);

        var dto = new BranchDto
        {
            Id = branch.Id,
            Name = branch.Name,
            Code = branch.Code,
            Cnpj = branch.Cnpj,
            Address = branch.Address,
            CreatedAt = branch.CreatedAt,
            UpdatedAt = branch.UpdatedAt
        };

        return Result<BranchDto>.Success(dto);
    }
}
