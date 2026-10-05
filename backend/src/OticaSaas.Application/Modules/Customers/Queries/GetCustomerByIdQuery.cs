using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Customers.DTOs;

namespace OticaSaas.Application.Modules.Customers.Queries;

public record GetCustomerByIdQuery(Guid Id) : IQuery<Result<CustomerDto>>;
