using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Customers.DTOs;

namespace OticaSaas.Application.Modules.Customers.Commands;

public record CreateCustomerCommand(CreateCustomerDto Customer) : ICommand<Result<Guid>>;
