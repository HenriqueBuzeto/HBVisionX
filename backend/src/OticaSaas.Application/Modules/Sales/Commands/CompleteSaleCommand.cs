using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;
using MediatR;

namespace OticaSaas.Application.Modules.Sales.Commands;

public record CompleteSaleCommand(Guid SaleId, CompleteSaleDto Request) : IRequest<Result<Guid>>;
