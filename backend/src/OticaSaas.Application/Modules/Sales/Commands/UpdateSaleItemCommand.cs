using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;

namespace OticaSaas.Application.Modules.Sales.Commands;

public record UpdateSaleItemCommand(Guid SaleId, Guid ItemId, UpdateSaleItemDto Request) : ICommand<Result>;
