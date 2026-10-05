using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;

namespace OticaSaas.Application.Modules.Sales.Queries;

public record GetSaleByIdQuery(Guid Id) : IQuery<Result<SaleDto>>;
