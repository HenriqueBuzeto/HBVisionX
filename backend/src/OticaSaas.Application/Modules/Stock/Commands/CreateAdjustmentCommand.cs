using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Stock.DTOs;

namespace OticaSaas.Application.Modules.Stock.Commands;

public record CreateAdjustmentCommand(CreateAdjustmentDto Adjustment) : ICommand<Result<StockMovementDto>>;
