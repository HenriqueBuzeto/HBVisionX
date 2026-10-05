using MediatR;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;

namespace OticaSaas.Application.Modules.Sales.Commands;

public record CancelSaleCommand(Guid SaleId, CancelSaleDto Request) : IRequest<Result<Guid>>;
