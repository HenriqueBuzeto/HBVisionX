using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Sales.DTOs;

namespace OticaSaas.Application.Modules.Sales.Commands;

public record AddSalePaymentCommand(Guid SaleId, AddSalePaymentDto Request) : ICommand<Result<Guid>>;
