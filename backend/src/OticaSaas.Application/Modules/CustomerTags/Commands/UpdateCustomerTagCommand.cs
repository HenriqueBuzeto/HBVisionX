using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerTags.DTOs;

namespace OticaSaas.Application.Modules.CustomerTags.Commands;

public record UpdateCustomerTagCommand(Guid Id, UpdateCustomerTagDto Tag) : ICommand<Result>;
