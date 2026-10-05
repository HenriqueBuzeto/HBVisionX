using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerGroups.DTOs;

namespace OticaSaas.Application.Modules.CustomerGroups.Queries;

public record GetCustomerGroupByIdQuery(Guid Id) : IQuery<Result<CustomerGroupDto>>;
