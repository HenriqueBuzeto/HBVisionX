using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerGroups.DTOs;

namespace OticaSaas.Application.Modules.CustomerGroups.Commands;

public record CreateCustomerGroupCommand(CreateCustomerGroupDto CustomerGroup) : ICommand<Result<Guid>>;
