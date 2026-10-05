using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerGroups.DTOs;

namespace OticaSaas.Application.Modules.CustomerGroups.Commands;

public record UpdateCustomerGroupCommand(Guid Id, UpdateCustomerGroupDto CustomerGroup) : ICommand<Result>;
