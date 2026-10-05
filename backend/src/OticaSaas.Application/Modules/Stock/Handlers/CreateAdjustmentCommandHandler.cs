using Microsoft.Extensions.Logging;
using OticaSaas.Application.Common;
using OticaSaas.Application.Modules.Stock.Commands;
using OticaSaas.Application.Modules.Stock.DTOs;
using OticaSaas.Application.Services.Inventory;
using OticaSaas.Domain.Constants;
using System.Threading;
using System.Threading.Tasks;
using System;
using StockMovementDto = OticaSaas.Application.Modules.Stock.DTOs.StockMovementDto;

namespace OticaSaas.Application.Modules.Stock.Handlers;

public class CreateAdjustmentCommandHandler : ICommandHandler<CreateAdjustmentCommand, Result<StockMovementDto>>
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IStockMovementService _stockMovementService;
    private readonly ILogger<CreateAdjustmentCommandHandler> _logger;

    public CreateAdjustmentCommandHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IStockMovementService stockMovementService,
        ILogger<CreateAdjustmentCommandHandler> logger)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _stockMovementService = stockMovementService;
        _logger = logger;
    }

    public async Task<Result<StockMovementDto>> Handle(CreateAdjustmentCommand command, CancellationToken cancellationToken)
    {
        return Result<StockMovementDto>.Failure("Ajustes manuais estão desativados temporariamente e dependem da aprovação via RBAC na próxima etapa.");
    }
}
