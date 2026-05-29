using OticaSaas.Application.Common;

namespace OticaSaas.Application.Modules.CustomerTags.Commands;

public record DeleteCustomerTagCommand(Guid Id) : ICommand<Result>;
