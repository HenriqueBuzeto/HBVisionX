using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerGroups.Commands;
using OticaSaas.Domain.Entities;
using OticaSaas.Infrastructure.Persistence.Repositories;

namespace OticaSaas.Application.Modules.CustomerGroups.Handlers;

public class DeleteCustomerGroupCommandHandler : ICommandHandler<DeleteCustomerGroupCommand, Result>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly CustomerGroupRepository _repository;
    private readonly ILogger<DeleteCustomerGroupCommandHandler> _logger;

    public DeleteCustomerGroupCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        CustomerGroupRepository repository,
        ILogger<DeleteCustomerGroupCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result> Handle(DeleteCustomerGroupCommand command, CancellationToken cancellationToken)
    {
        if (!_currentTenant.IsAuthenticated)
        {
            return Result.Failure("Tenant não autenticado");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure("Usuário não autenticado");
        }

        var customerGroup = await _repository.GetByIdAsync(command.Id, _currentTenant.TenantId!.Value, cancellationToken);
        if (customerGroup == null)
        {
            return Result.Failure("Grupo de clientes não encontrado");
        }

        customerGroup.DeletedAt = DateTime.UtcNow;
        customerGroup.UpdatedBy = _currentUser.UserId!.Value;

        _repository.Delete(customerGroup);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Grupo de clientes excluído: {CustomerGroupId} - {CustomerGroupName} - TenantId: {TenantId} - UserId: {UserId}",
            customerGroup.Id, customerGroup.Name, customerGroup.TenantId, customerGroup.DeletedBy);

        return Result.Success();
    }
}
