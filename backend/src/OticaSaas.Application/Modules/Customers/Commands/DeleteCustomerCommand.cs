using OticaSaas.Application.Common;

namespace OticaSaas.Application.Modules.Customers.Commands;

public record DeleteCustomerCommand(Guid Id) : ICommand<Result>;
