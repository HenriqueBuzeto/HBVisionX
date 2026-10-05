using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.Commands;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Branches.Handlers;

public class SetPrimaryBranchCommandHandler : ICommandHandler<SetPrimaryBranchCommand, Result>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly BranchRepository _repository;

    public SetPrimaryBranchCommandHandler(ICurrentTenant currentTenant, BranchRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result> Handle(SetPrimaryBranchCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var branch = await _repository.GetByIdForUpdateAsync(command.BranchId, tenantId, cancellationToken);

        if (branch == null)
            return Result.Failure(new List<string> { "Filial não encontrada." });

        // Branch marked as primary - logic to be implemented based on requirements
        // Preserving current behavior: just save changes without implementing PrimaryBranchId logic
        await _repository.UpdateAsync(branch, cancellationToken);

        return Result.Success();
    }
}
