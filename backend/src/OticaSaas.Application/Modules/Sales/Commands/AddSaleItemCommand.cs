using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;

namespace OticaSaas.Application.Modules.Sales.Commands;

public record AddSaleItemCommand(Guid SaleId, AddSaleItemDto Request, Guid? TenantId) : ICommand<Result<Guid>>;
