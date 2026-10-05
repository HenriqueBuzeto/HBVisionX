using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.Commands;
using OticaSaas.Application.Modules.Branches.DTOs;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Branches.Handlers;

public class UpdateBranchCommandHandler : ICommandHandler<UpdateBranchCommand, Result<BranchDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly BranchRepository _repository;

    public UpdateBranchCommandHandler(ICurrentTenant currentTenant, BranchRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result<BranchDto>> Handle(UpdateBranchCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var branch = await _repository.GetByIdForUpdateAsync(command.Id, tenantId, cancellationToken);

        if (branch == null)
            return Result<BranchDto>.Failure(new List<string> { "Filial não encontrada." });

        var request = command.Request;

        branch.Name = request.Name;
        branch.Code = request.Code;
        branch.Cnpj = request.Cnpj;
        branch.Address = request.Address;
        branch.UpdatedAt = DateTimeOffset.UtcNow;

        await _repository.UpdateAsync(branch, cancellationToken);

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
