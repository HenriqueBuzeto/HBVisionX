using OticaSaas.Application.Common;

namespace OticaSaas.Application.Modules.CustomerGroups.Commands;

public record DeleteCustomerGroupCommand(Guid Id) : ICommand<Result>;
