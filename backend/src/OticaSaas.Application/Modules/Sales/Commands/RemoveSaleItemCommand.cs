using OticaSaas.Application.Common;

namespace OticaSaas.Application.Modules.Sales.Commands;

public record RemoveSaleItemCommand(Guid SaleId, Guid ItemId) : ICommand<Result>;
