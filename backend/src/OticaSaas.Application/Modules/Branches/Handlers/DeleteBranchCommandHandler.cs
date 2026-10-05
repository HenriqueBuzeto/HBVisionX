using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Branches.Commands;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.Branches.Handlers;

public class DeleteBranchCommandHandler : ICommandHandler<DeleteBranchCommand, Result>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly BranchRepository _repository;

    public DeleteBranchCommandHandler(ICurrentTenant currentTenant, BranchRepository repository)
    {
        _currentTenant = currentTenant;
        _repository = repository;
    }

    public async Task<Result> Handle(DeleteBranchCommand command, CancellationToken cancellationToken)
    {
        var tenantId = _currentTenant.TenantId!.Value;
        var branch = await _repository.GetByIdForUpdateAsync(command.Id, tenantId, cancellationToken);

        if (branch == null)
            return Result.Failure(new List<string> { "Filial não encontrada." });

        await _repository.SoftDeleteAsync(branch, cancellationToken);

        return Result.Success();
    }
}
