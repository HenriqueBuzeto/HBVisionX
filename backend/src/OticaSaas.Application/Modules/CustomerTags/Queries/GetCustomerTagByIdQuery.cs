using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.CustomerTags.DTOs;

namespace OticaSaas.Application.Modules.CustomerTags.Queries;

public record GetCustomerTagByIdQuery(Guid Id) : IQuery<Result<CustomerTagDto>>;
