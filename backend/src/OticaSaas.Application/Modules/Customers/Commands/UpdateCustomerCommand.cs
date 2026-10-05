using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Customers.DTOs;

namespace OticaSaas.Application.Modules.Customers.Commands;

public record UpdateCustomerCommand(Guid Id, UpdateCustomerDto Customer) : ICommand<Result>;
